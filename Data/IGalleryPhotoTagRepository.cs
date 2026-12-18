using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Data;

/// <summary>
/// Local SQLite persistence for caregiver <see cref="GalleryPhotoTag"/> records (issue #140).
/// </summary>
public interface IGalleryPhotoTagRepository
{
    /// <summary>Gets all tags attached to <paramref name="photoId"/> ordered by kind and label.</summary>
    Task<IReadOnlyList<GalleryPhotoTag>> GetTagsForPhotoAsync(Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Gets all stored photo tags across all galleries.</summary>
    Task<IReadOnlyList<GalleryPhotoTag>> GetAllTagsAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a tag unless an identical <c>(PhotoId, Kind, Label)</c> tag already exists; returns the stored tag.</summary>
    Task<GalleryPhotoTag> AddTagAsync(GalleryPhotoTag tag, CancellationToken cancellationToken = default);

    /// <summary>Deletes a tag by its identifier.</summary>
    Task DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default);

    /// <summary>Deletes all tags attached to <paramref name="photoId"/>.</summary>
    Task DeleteTagsForPhotoAsync(Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Gets one tag by its identifier, or <c>null</c> if it does not exist.</summary>
    Task<GalleryPhotoTag?> GetTagAsync(Guid tagId, CancellationToken cancellationToken = default);
}
