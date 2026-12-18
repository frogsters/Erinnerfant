using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Services.Galleries;

/// <summary>Outcome of importing picked device photos into a curated gallery (issue #128).</summary>
/// <param name="Added">Photos that were copied and persisted successfully.</param>
/// <param name="Failed">Number of files that could not be imported (unsupported extension or I/O error).</param>
public sealed record GalleryPhotoImportResult(IReadOnlyList<GalleryPhotoItem> Added, int Failed);
