namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Downloads, validates and locally caches icons for start-page URL shortcuts (issue #160).
/// Never throws on network or I/O errors; callers fall back to a Material glyph badge.
/// </summary>
public interface IShortcutIconService
{
    /// <summary>
    /// Attempts to discover and download a favicon or Apple Touch Icon for <paramref name="pageUri"/>
    /// and saves it locally for offline use.
    /// </summary>
    /// <returns>The local file path on success, or <c>null</c> when no valid icon could be retrieved.</returns>
    Task<string?> FetchAndCacheFaviconAsync(Uri pageUri, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a caregiver-picked local photo into the shortcut icon store so it remains available permanently.
    /// </summary>
    /// <returns>The stored local file path on success, or <c>null</c> if the copy failed.</returns>
    Task<string?> ImportLocalPhotoAsync(string sourcePath, CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a caregiver-picked photo stream into the shortcut icon store with a strict size cap.
    /// </summary>
    /// <returns>The stored local file path on success, or <c>null</c> if the copy failed.</returns>
    Task<string?> ImportPhotoStreamAsync(Stream sourceStream, string? fileName, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a previously cached icon file if it resides inside this service's storage folder.
    /// </summary>
    void DeleteIconIfOwned(string? iconPath);
}
