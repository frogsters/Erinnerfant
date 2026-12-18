namespace Erinnerfant.Services.Photos;

/// <summary>
/// An own photo of the picked photos, before the photo pool filters and orders it.
/// </summary>
/// <param name="Source">The file path or content URI.</param>
/// <param name="FileName">The file or display name, e.g. <c>Screenshot_20261211.png</c>.</param>
/// <param name="FolderPath">The folder or album, e.g. <c>DCIM/Screenshots/</c>; <c>null</c> if unknown.</param>
/// <param name="AddedAt">When the photo was added to the device or the app.</param>
/// <param name="Width">The width in pixels if the source already knows it, otherwise 0.</param>
/// <param name="Height">The height in pixels if the source already knows it, otherwise 0.</param>
/// <param name="IsMarkedAsScreenshot">
/// Whether the platform itself marks the photo as a screenshot, e.g. <c>PHAssetMediaSubtype.PhotoScreenshot</c> on iOS.
/// </param>
/// <param name="Caption">Optional personal description carried by a curated gallery photo (issue #128).</param>
public sealed record PhotoCandidate(
    string Source,
    string? FileName,
    string? FolderPath,
    DateTimeOffset AddedAt,
    int Width = 0,
    int Height = 0,
    bool IsMarkedAsScreenshot = false,
    string? Caption = null)
{
    /// <summary>Gets a value indicating whether <see cref="Width"/> and <see cref="Height"/> are known.</summary>
    public bool HasKnownSize => Width > 0 && Height > 0;
}
