using Erinnerfant.Models.Photos;

namespace Erinnerfant.Data;

/// <summary>
/// Stores the paths of the generated photo previews in SQLite.
/// </summary>
public interface IPhotoThumbnailRepository
{
    /// <summary>Gets the stored previews of <paramref name="sources"/>, keyed by source; unknown sources are missing.</summary>
    Task<IReadOnlyDictionary<string, PhotoThumbnail>> GetAsync(IReadOnlyCollection<string> sources);

    /// <summary>Adds or replaces the preview of <see cref="PhotoThumbnail.Source"/>.</summary>
    Task SaveAsync(PhotoThumbnail thumbnail);

    /// <summary>Removes the stored preview of <paramref name="source"/>, e.g. when its file is gone.</summary>
    Task DeleteAsync(string source);
}
