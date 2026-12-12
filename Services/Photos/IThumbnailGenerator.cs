namespace Erinnerfant.Services.Photos;

/// <summary>
/// Platform service writing a downscaled JPEG preview of a photo, e.g. with the Android <c>BitmapFactory</c>.
/// </summary>
public interface IThumbnailGenerator
{
    /// <summary>Gets a value indicating whether previews can be generated on this platform.</summary>
    bool IsSupported { get; }

    /// <summary>Writes a JPEG preview of <paramref name="source"/> whose longer side is at most <paramref name="maxSide"/>.</summary>
    /// <param name="source">The file path or content URI of the photo.</param>
    /// <param name="targetPath">The file to write.</param>
    /// <param name="maxSide">The longest side of the preview in pixels.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns><c>true</c> if the preview was written. Never throws for unreadable photos.</returns>
    Task<bool> TryCreateAsync(string source, string targetPath, int maxSide, CancellationToken cancellationToken = default);
}
