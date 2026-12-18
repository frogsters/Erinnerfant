namespace Erinnerfant.Models.Galleries;

/// <summary>
/// A gallery photo resolved to its full local file path and parent gallery title (issue #128).
/// </summary>
/// <param name="Photo">The stored photo record.</param>
/// <param name="FilePath">Full local path to the image file.</param>
/// <param name="GalleryTitle">Display title of the gallery containing this photo.</param>
public sealed record GalleryPhotoItem(GalleryPhoto Photo, string FilePath, string GalleryTitle);
