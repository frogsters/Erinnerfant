namespace Erinnerfant.Services.Photos;

/// <summary>
/// Recognizes screenshots, so they never take a place in the photo pool (issue #34): a file name containing
/// "Screenshot", a screenshots folder such as <c>DCIM/Screenshots</c> or <c>Pictures/Screenshots</c>, or a photo the
/// platform marks as screenshot.
/// </summary>
public static class ScreenshotFilter
{
    private static readonly string[] Markers = ["screenshot", "screen_shot", "screen shot", "bildschirmfoto"];

    /// <summary>Gets a value indicating whether <paramref name="candidate"/> is a screenshot.</summary>
    public static bool IsScreenshot(PhotoCandidate candidate)
    {
        ArgumentNullException.ThrowIfNull(candidate);
        return candidate.IsMarkedAsScreenshot || IsScreenshotName(candidate.FileName) || IsScreenshotFolder(candidate.FolderPath);
    }

    /// <summary>Gets a value indicating whether a file name marks a screenshot; the case is ignored.</summary>
    public static bool IsScreenshotName(string? fileName) => ContainsMarker(fileName);

    /// <summary>Gets a value indicating whether a folder, album or relative path is a screenshots folder.</summary>
    public static bool IsScreenshotFolder(string? folderPath) => ContainsMarker(folderPath);

    private static bool ContainsMarker(string? text) =>
        !string.IsNullOrWhiteSpace(text) && Markers.Any(m => text.Contains(m, StringComparison.OrdinalIgnoreCase));
}
