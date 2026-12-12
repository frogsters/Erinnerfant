namespace Erinnerfant.Services.Photos;

/// <summary>
/// Downscaled previews of own photos, generated in the background and remembered in SQLite, so diary tiles never decode
/// a full-resolution photo while scrolling. The originals are only loaded for the fullscreen view.
/// </summary>
public interface IPhotoThumbnailService
{
    /// <summary>Gets the previews already generated for <paramref name="sources"/>, keyed by source.</summary>
    /// <returns>The preview paths whose files still exist. Never throws.</returns>
    Task<IReadOnlyDictionary<string, string>> GetCachedAsync(IReadOnlyCollection<string> sources, CancellationToken cancellationToken = default);

    /// <summary>Generates the missing previews of <paramref name="sources"/> on a background thread.</summary>
    /// <returns>The preview paths of all sources that have one now. Never throws.</returns>
    Task<IReadOnlyDictionary<string, string>> EnsureAsync(IReadOnlyCollection<string> sources, CancellationToken cancellationToken = default);
}
