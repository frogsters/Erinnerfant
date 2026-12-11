using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// <see cref="IPickedPhotoStore"/> keeping one local copy per picked photo in a folder of the app data; the time a
/// photo was added is the time of its copy, so the newest picks come first.
/// </summary>
public sealed class FilePickedPhotoStore : IPickedPhotoStore
{
    /// <summary>The most photos kept, so the app data cannot grow without limit.</summary>
    public const int MaxPhotos = 500;

    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp", ".heic", ".heif"
    };

    private readonly PhotoStorageOptions _options;
    private readonly TimeProvider _time;
    private readonly ILogger<FilePickedPhotoStore> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="FilePickedPhotoStore"/> class.
    /// </summary>
    public FilePickedPhotoStore(PhotoStorageOptions options, TimeProvider time, ILogger<FilePickedPhotoStore> logger)
    {
        _options = options;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<PhotoCandidate>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.Run<IReadOnlyList<PhotoCandidate>>(
            () => ListFiles()
                .Select(path => new PhotoCandidate(path, Path.GetFileName(path), null, new DateTimeOffset(File.GetLastWriteTimeUtc(path), TimeSpan.Zero)))
                .ToList(),
            cancellationToken);

    /// <inheritdoc />
    public async Task<PhotoImportResult> ImportAsync(IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(files);
        int imported = 0, screenshots = 0, failed = 0;
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            Directory.CreateDirectory(_options.Directory);
            var count = ListFiles().Count;
            foreach (var file in files)
            {
                var extension = Path.GetExtension(file.FileName);
                if (ScreenshotFilter.IsScreenshotName(file.FileName))
                {
                    screenshots++;
                }
                else if (!Extensions.Contains(extension) || count >= MaxPhotos)
                {
                    failed++;
                }
                else if (await CopyAsync(file, extension, cancellationToken).ConfigureAwait(false))
                {
                    imported++;
                    count++;
                }
                else
                {
                    failed++;
                }
            }
        }
        finally
        {
            _gate.Release();
        }

        _logger.LogInformation("Picked photos: {Imported} added, {Screenshots} screenshots left out, {Failed} failed", imported, screenshots, failed);
        return new PhotoImportResult(imported, screenshots, failed);
    }

    /// <inheritdoc />
    public async Task ClearAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (var path in ListFiles())
            {
                File.Delete(path);
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private List<string> ListFiles() =>
        Directory.Exists(_options.Directory)
            ? Directory.EnumerateFiles(_options.Directory).Where(p => Extensions.Contains(Path.GetExtension(p))).ToList()
            : [];

    private async Task<bool> CopyAsync(PickedPhotoFile file, string extension, CancellationToken cancellationToken)
    {
        var target = Path.Combine(_options.Directory, $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}");
        try
        {
            await using (var source = await file.OpenAsync(cancellationToken).ConfigureAwait(false))
            await using (var copy = File.Create(target))
            {
                await source.CopyToAsync(copy, cancellationToken).ConfigureAwait(false);
            }

            File.SetLastWriteTimeUtc(target, _time.GetUtcNow().UtcDateTime);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Copying a picked photo failed");
            if (File.Exists(target))
            {
                File.Delete(target);
            }

            return false;
        }
    }
}
