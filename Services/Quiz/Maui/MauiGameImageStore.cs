using System.Security.Cryptography;
using System.Text;
using Erinnerfant.Models.Photos;
using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz.Maui;

/// <summary>
/// <see cref="IGameImageStore"/> copying bundled illustrations and own photos into the app's cache folder, so every
/// puzzle piece reads the same local file. A photo that is too small for the puzzle is replaced by a built-in photo.
/// </summary>
public sealed class MauiGameImageStore : IGameImageStore
{
    private const string CacheFolderName = "games";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly IImageSizeReader _sizes;
    private readonly ILogger<MauiGameImageStore> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiGameImageStore"/> class.
    /// </summary>
    public MauiGameImageStore(IImageSizeReader sizes, ILogger<MauiGameImageStore> logger)
    {
        _sizes = sizes;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<string> GetPhotoFileAsync(PuzzlePhoto photo, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photo);
        var file = photo.Kind == PuzzlePhotoKind.BuiltIn
            ? await GetArtFileAsync(photo.Source, cancellationToken)
            : await CopyPhotoAsync(photo.Source, cancellationToken);
        if (file is not null && (photo.Kind == PuzzlePhotoKind.BuiltIn || await IsLargeEnoughAsync(file, cancellationToken)))
        {
            return file;
        }

        // A photo that is gone, unreadable or too small must not end the game or make it blurry.
        return await GetArtFileAsync(GameArt.BuiltInPuzzlePhotos[0], cancellationToken)
            ?? throw new FileNotFoundException("The built-in puzzle photo is missing.", GameArt.BuiltInPuzzlePhotos[0]);
    }

    /// <inheritdoc />
    public async Task<string?> GetPoolPhotoFileAsync(PoolPhoto photo, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(photo);
        return photo.IsBundled
            ? await GetArtFileAsync(photo.Source, cancellationToken)
            : await CopyPhotoAsync(photo.Source, cancellationToken);
    }

    /// <inheritdoc />
    public async Task<string?> GetArtFileAsync(string assetName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(assetName);
        var target = CachePath(assetName.Replace('/', '_'));
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (File.Exists(target) && new FileInfo(target).Length > 0)
            {
                return target;
            }

            await using var source = await FileSystem.OpenAppPackageFileAsync(assetName);
            await WriteAsync(source, target, cancellationToken);
            return target;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Copying the game illustration {Asset} failed", assetName);
            return null;
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<bool> IsLargeEnoughAsync(string file, CancellationToken cancellationToken)
    {
        var size = await _sizes.ReadAsync(file, cancellationToken);
        if (size is { IsLargeEnoughForPuzzle: true })
        {
            return true;
        }

        _logger.LogWarning("A puzzle photo is smaller than {Minimum} pixels, a built-in photo is used instead", PhotoSize.MinimumPuzzleSide);
        return false;
    }

    private async Task<string?> CopyPhotoAsync(string source, CancellationToken cancellationToken)
    {
        try
        {
#if ANDROID
            if (source.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            {
                var resolver = Android.App.Application.Context.ContentResolver;
                await using var stream = resolver?.OpenInputStream(Android.Net.Uri.Parse(source)!);
                if (stream is null)
                {
                    return null;
                }

                // Contact photos can change, so each new round copies the current one.
                var target = CachePath($"photo_{Hash(source)}.jpg");
                await _gate.WaitAsync(cancellationToken);
                try
                {
                    await WriteAsync(stream, target, cancellationToken);
                }
                finally
                {
                    _gate.Release();
                }

                return target;
            }
#endif
            return File.Exists(source) ? source : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "A puzzle photo could not be read, a built-in photo is used instead");
            return null;
        }
    }

    private static async Task WriteAsync(Stream source, string target, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        var temporary = target + ".tmp";
        await using (var file = File.Create(temporary))
        {
            await source.CopyToAsync(file, cancellationToken);
        }

        File.Move(temporary, target, overwrite: true);
    }

    private static string CachePath(string fileName) => Path.Combine(FileSystem.CacheDirectory, CacheFolderName, fileName);

    private static string Hash(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)))[..16];
}
