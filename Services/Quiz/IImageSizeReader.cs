namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Reads the pixel size of an image from its header, so a large photo is never decoded into memory just to measure it.
/// </summary>
public interface IImageSizeReader
{
    /// <summary>Reads the size of the image at <paramref name="source"/>.</summary>
    /// <param name="source">A file path or a content URI.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The size, or <c>null</c> if the image is missing or unreadable. Never throws.</returns>
    Task<PhotoSize?> ReadAsync(string source, CancellationToken cancellationToken = default);
}
