using Erinnerfant.Models.Galleries;
using Erinnerfant.Services.Photos;

namespace Erinnerfant.Services.Galleries;

/// <summary>
/// Manages curated memory galleries, their durable local photo files, descriptions, game sharing and start page widget pool (issue #128).
/// </summary>
public interface IPhotoGalleryService
{
    /// <summary>Raised whenever galleries or their photos change.</summary>
    event EventHandler? Changed;

    /// <summary>Gets all galleries in display order with their photo counts and resolved cover image paths.</summary>
    Task<IReadOnlyList<GallerySummary>> GetGalleriesAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets one gallery by its identifier, or <c>null</c> if none exists.</summary>
    Task<PhotoGallery?> GetGalleryAsync(Guid galleryId, CancellationToken cancellationToken = default);

    /// <summary>Gets all available photos of <paramref name="galleryId"/> in display order.</summary>
    Task<IReadOnlyList<GalleryPhotoItem>> GetPhotosAsync(Guid galleryId, CancellationToken cancellationToken = default);

    /// <summary>Creates a new gallery with <paramref name="title"/> at the end of the list.</summary>
    Task<PhotoGallery> CreateGalleryAsync(string title, CancellationToken cancellationToken = default);

    /// <summary>Updates a gallery's title, flags or cover photo.</summary>
    Task UpdateGalleryAsync(PhotoGallery gallery, CancellationToken cancellationToken = default);

    /// <summary>Moves <paramref name="galleryId"/> by <paramref name="offset"/> positions in the gallery order.</summary>
    Task MoveGalleryAsync(Guid galleryId, int offset, CancellationToken cancellationToken = default);

    /// <summary>Deletes a gallery, its photo records and all locally stored photo files belonging to it.</summary>
    Task DeleteGalleryAsync(Guid galleryId, CancellationToken cancellationToken = default);

    /// <summary>Copies picked device photos into durable local storage and appends them to <paramref name="galleryId"/>.</summary>
    Task<GalleryPhotoImportResult> AddPhotosAsync(Guid galleryId, IReadOnlyList<PickedPhotoFile> files, CancellationToken cancellationToken = default);

    /// <summary>Updates the optional personal description of one photo.</summary>
    Task UpdatePhotoCaptionAsync(Guid photoId, string? caption, CancellationToken cancellationToken = default);

    /// <summary>Sets <paramref name="photoId"/> as the cover photo of <paramref name="galleryId"/>.</summary>
    Task SetCoverPhotoAsync(Guid galleryId, Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Moves <paramref name="photoId"/> by <paramref name="offset"/> positions within <paramref name="galleryId"/>.</summary>
    Task MovePhotoAsync(Guid galleryId, Guid photoId, int offset, CancellationToken cancellationToken = default);

    /// <summary>Deletes one photo record and its local copy, updating the gallery cover if necessary.</summary>
    Task DeletePhotoAsync(Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Gets all available photos from galleries where <see cref="PhotoGallery.IsEnabledForGames"/> is enabled.</summary>
    Task<IReadOnlyList<GalleryPhotoItem>> GetGamePhotosAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets all available photos from galleries where <see cref="PhotoGallery.ShowInDashboardWidget"/> is enabled.</summary>
    Task<IReadOnlyList<GalleryPhotoItem>> GetDashboardWidgetPhotosAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets all person and place tags attached to <paramref name="photoId"/> (issue #140).</summary>
    Task<IReadOnlyList<GalleryPhotoTag>> GetPhotoTagsAsync(Guid photoId, CancellationToken cancellationToken = default);

    /// <summary>Gets all person and place tags across all gallery photos (issue #140).</summary>
    Task<IReadOnlyList<GalleryPhotoTag>> GetAllPhotoTagsAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds a person or place tag to <paramref name="photoId"/> and updates the knowledge database (issue #140).</summary>
    Task<GalleryPhotoTag?> AddPhotoTagAsync(Guid photoId, GalleryPhotoTagKind kind, string label, Guid? referenceId = null, CancellationToken cancellationToken = default);

    /// <summary>Removes a person or place tag and updates the knowledge database (issue #140).</summary>
    Task RemovePhotoTagAsync(Guid tagId, CancellationToken cancellationToken = default);
}
