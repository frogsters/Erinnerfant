using System.Security.Cryptography;
using System.Text;
using Erinnerfant.Data;
using Erinnerfant.Models.Photos;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// Default <see cref="IPhotoThumbnailService"/>: JPEG previews in the cache folder, named after a hash of the source,
/// with their paths in the <see cref="PhotoThumbnail"/> table.
/// </summary>
public sealed class PhotoThumbnailService : IPhotoThumbnailService
{
    private readonly IPhotoThumbnailRepository _repository;
    private readonly IThumbnailGenerator _generator;
    private readonly ThumbnailOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PhotoThumbnailService> _logger;
    private readonly SemaphoreSlim _generationLock = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoThumbnailService"/> class.
    /// </summary>
    public PhotoThumbnailService(
        IPhotoThumbnailRepository repository,
        IThumbnailGenerator generator,
        ThumbnailOptions options,
        TimeProvider timeProvider,
        ILogger<PhotoThumbnailService> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        _repository = repository;
        _generator = generator;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> GetCachedAsync(IReadOnlyCollection<string> sources, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sources);
        try
        {
            var stored = await _repository.GetAsync(sources).ConfigureAwait(false);
            return stored.Values
                .Where(t => File.Exists(t.ThumbnailPath))
                .ToDictionary(t => t.Source, t => t.ThumbnailPath, StringComparer.Ordinal);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the photo previews failed");
            return new Dictionary<string, string>(StringComparer.Ordinal);
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, string>> EnsureAsync(IReadOnlyCollection<string> sources, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var result = new Dictionary<string, string>(await GetCachedAsync(sources, cancellationToken).ConfigureAwait(false), StringComparer.Ordinal);
        var missing = sources.Distinct(StringComparer.Ordinal).Where(s => !result.ContainsKey(s)).ToList();
        if (missing.Count == 0 || !_generator.IsSupported)
        {
            return result;
        }

        // One generation at a time keeps the memory of decoding large photos low on older phones.
        await _generationLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await Task.Run(() => GenerateAsync(missing, result, cancellationToken), cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            _logger.LogDebug("Generating photo previews was canceled");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Generating the photo previews failed");
        }
        finally
        {
            _generationLock.Release();
        }

        return result;
    }

    /// <summary>Gets the preview file of <paramref name="source"/>: a stable hash, so a source always maps to one file.</summary>
    public static string GetFileName(string source)
    {
        ArgumentNullException.ThrowIfNull(source);
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)))[..32].ToLowerInvariant() + ".jpg";
    }

    private async Task GenerateAsync(IReadOnlyList<string> sources, Dictionary<string, string> result, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_options.Directory);
        foreach (var source in sources)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var path = Path.Combine(_options.Directory, GetFileName(source));
            if (!await _generator.TryCreateAsync(source, path, _options.MaxSide, cancellationToken).ConfigureAwait(false))
            {
                _logger.LogDebug("No preview for photo {Source}", source);
                continue;
            }

            await _repository.SaveAsync(new PhotoThumbnail
            {
                Source = source,
                ThumbnailPath = path,
                CreatedAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            }).ConfigureAwait(false);
            lock (result)
            {
                result[source] = path;
            }
        }
    }
}
