namespace Erinnerfant.Models.Photos;

/// <summary>
/// A photo offered by the central photo pool (issue #34).
/// </summary>
/// <param name="Source">
/// A file path or content URI for own and contact photos, or the app package asset name of a bundled photo.
/// </param>
/// <param name="Kind">Where the photo comes from.</param>
/// <param name="DisplayName">The name shown with a contact photo or comic portrait; <c>null</c> for other photos.</param>
/// <param name="AddedAt">When an own photo was added to the device or the app; <c>null</c> for other photos.</param>
/// <param name="Caption">Optional personal description carried by a curated gallery photo (issue #128).</param>
public sealed record PoolPhoto(string Source, PoolPhotoKind Kind, string? DisplayName = null, DateTimeOffset? AddedAt = null, string? Caption = null)
{
    /// <summary>Gets a value indicating whether the photo is an app package asset rather than a file of the user.</summary>
    public bool IsBundled => Kind is PoolPhotoKind.PlaceholderPhoto or PoolPhotoKind.ComicPortrait;
}
