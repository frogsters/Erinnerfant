namespace Erinnerfant.Services.Galleries;

/// <summary>
/// Tracks conscious gallery photo views for the picture riddle (issues #138, #141).
/// Only views in the gallery viewer count; the home-screen photo widget and the picture puzzle never call this tracker.
/// </summary>
public interface IPhotoViewTracker
{
    /// <summary>
    /// Records a gallery view of <paramref name="photoId"/> if <paramref name="visibleDuration"/> reaches the minimum
    /// duration (3 s) and the debounce window (10 min) has passed. Returns <c>true</c> if the view was counted.
    /// </summary>
    Task<bool> RecordGalleryViewAsync(Guid photoId, TimeSpan visibleDuration, CancellationToken cancellationToken = default);

    /// <summary>Marks <paramref name="photoId"/> as excluded from future picture riddles ("Kenne ich nicht").</summary>
    Task ExcludeFromRiddleAsync(Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Re-enables <paramref name="photoId"/> for future picture riddles (caregiver action).</summary>
    Task IncludeInRiddleAsync(Guid photoId, CancellationToken cancellationToken = default);
}
