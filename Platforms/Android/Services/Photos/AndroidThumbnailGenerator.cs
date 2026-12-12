using Android.Graphics;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidUri = Android.Net.Uri;

namespace Erinnerfant.Platforms.Android.Services.Photos;

/// <summary>
/// Writes photo previews with the Android <see cref="BitmapFactory"/>: the bounds are read first, the photo is decoded
/// with a power-of-two sample size close to the preview size and scaled down to it, so a 50-megapixel photo never has to
/// fit into memory at full resolution.
/// </summary>
public sealed class AndroidThumbnailGenerator : IThumbnailGenerator
{
    private const int JpegQuality = 82;

    private readonly ILogger<AndroidThumbnailGenerator> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidThumbnailGenerator"/> class.
    /// </summary>
    public AndroidThumbnailGenerator(ILogger<AndroidThumbnailGenerator> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public async Task<bool> TryCreateAsync(string source, string targetPath, int maxSide, CancellationToken cancellationToken = default)
    {
        try
        {
            var bounds = new BitmapFactory.Options { InJustDecodeBounds = true };
            using (var stream = Open(source))
            {
                if (stream is null)
                {
                    return false;
                }

                await BitmapFactory.DecodeStreamAsync(stream, null, bounds).ConfigureAwait(false);
            }

            if (bounds.OutWidth <= 0 || bounds.OutHeight <= 0)
            {
                return false;
            }

            cancellationToken.ThrowIfCancellationRequested();
            var options = new BitmapFactory.Options { InSampleSize = GetSampleSize(bounds.OutWidth, bounds.OutHeight, maxSide) };
            using var input = Open(source);
            using var decoded = input is null ? null : await BitmapFactory.DecodeStreamAsync(input, null, options).ConfigureAwait(false);
            if (decoded is null)
            {
                return false;
            }

            var scale = Math.Min(1d, (double)maxSide / Math.Max(decoded.Width, decoded.Height));
            using var scaled = scale < 1
                ? Bitmap.CreateScaledBitmap(decoded, Math.Max(1, (int)(decoded.Width * scale)), Math.Max(1, (int)(decoded.Height * scale)), true)
                : null;
            await using var output = File.Create(targetPath);
            return await (scaled ?? decoded).CompressAsync(Bitmap.CompressFormat.Jpeg!, JpegQuality, output).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Creating the preview of photo {Source} failed", source);
            TryDelete(targetPath);
            return false;
        }
    }

    /// <summary>Gets the largest power of two that keeps both sides at least <paramref name="maxSide"/> after sampling.</summary>
    private static int GetSampleSize(int width, int height, int maxSide)
    {
        var sample = 1;
        while (Math.Max(width, height) / (sample * 2) >= maxSide)
        {
            sample *= 2;
        }

        return sample;
    }

    private static Stream? Open(string source) =>
        source.StartsWith("content://", StringComparison.OrdinalIgnoreCase)
            ? AndroidApplication.Context.ContentResolver?.OpenInputStream(AndroidUri.Parse(source)!)
            : File.Exists(source) ? File.OpenRead(source) : null;

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // A half-written preview is regenerated next time anyway.
        }
    }
}
