namespace Erinnerfant.Models.Galleries;

/// <summary>
/// A curated gallery paired with its current photo count and resolved cover image path (issue #128).
/// </summary>
/// <param name="Gallery">The gallery record.</param>
/// <param name="PhotoCount">Number of available photos in the gallery.</param>
/// <param name="CoverFilePath">Full local path to the cover image, or <c>null</c> when the gallery has no available photos.</param>
public sealed record GallerySummary(PhotoGallery Gallery, int PhotoCount, string? CoverFilePath);
