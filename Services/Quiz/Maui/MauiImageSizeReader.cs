using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz.Maui;

/// <summary>
/// <see cref="IImageSizeReader"/> reading only the bounds of an image, so even a photo of many megapixels is measured
/// without decoding its pixels into memory.
/// </summary>
public sealed class MauiImageSizeReader : IImageSizeReader
{
    private readonly ILogger<MauiImageSizeReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiImageSizeReader"/> class.
    /// </summary>
    public MauiImageSizeReader(ILogger<MauiImageSizeReader> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<PhotoSize?> ReadAsync(string source, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return Task.FromResult<PhotoSize?>(null);
        }

        return Task.Run(() => Read(source), cancellationToken);
    }

    private PhotoSize? Read(string source)
    {
        try
        {
#if ANDROID
            var options = new Android.Graphics.BitmapFactory.Options { InJustDecodeBounds = true };
            if (source.StartsWith("content://", StringComparison.OrdinalIgnoreCase))
            {
                using var stream = Android.App.Application.Context.ContentResolver?.OpenInputStream(Android.Net.Uri.Parse(source)!);
                if (stream is null)
                {
                    return null;
                }

                Android.Graphics.BitmapFactory.DecodeStream(stream, null, options);
            }
            else if (File.Exists(source))
            {
                Android.Graphics.BitmapFactory.DecodeFile(source, options);
            }
            else
            {
                return null;
            }

            return options.OutWidth > 0 && options.OutHeight > 0 ? new PhotoSize(options.OutWidth, options.OutHeight) : null;
#else
            return null;
#endif
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "The size of a puzzle photo could not be read");
            return null;
        }
    }
}
