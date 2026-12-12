using Erinnerfant.Services.Diary;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// Reads the own photos of a period for the diary: the photos picked into the app and, with the photo permission,
/// the device gallery.
/// </summary>
public interface IDiaryPhotoReader
{
    /// <summary>Gets the photos taken or added from <paramref name="firstDay"/> through <paramref name="lastDay"/>.</summary>
    /// <returns>The photos in chronological order; empty if none can be read. Never throws.</returns>
    Task<IReadOnlyList<DiaryPhoto>> GetPhotosAsync(DateOnly firstDay, DateOnly lastDay, CancellationToken cancellationToken = default);
}
