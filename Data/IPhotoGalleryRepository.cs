using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Data;

/// <summary>
/// Persists curated <see cref="PhotoGallery"/> records and their <see cref="GalleryPhoto"/> entries in SQLite (issue #128).
/// </summary>
public interface IPhotoGalleryRepository
{
    /// <summary>Gets all galleries ordered by <see cref="PhotoGallery.SortOrder"/> and creation time.</summary>
    Task<List<PhotoGallery>> GetGalleriesAsync();

    /// <summary>Gets one gallery by its identifier, or <c>null</c> if none exists.</summary>
    Task<PhotoGallery?> GetGalleryAsync(Guid galleryId);

    /// <summary>Inserts or updates one gallery.</summary>
    Task SaveGalleryAsync(PhotoGallery gallery);

    /// <summary>Inserts or updates multiple galleries in a single transaction.</summary>
    Task SaveGalleriesAsync(IEnumerable<PhotoGallery> galleries);

    /// <summary>Deletes a gallery and all of its photo records in a single transaction.</summary>
    Task DeleteGalleryAsync(Guid galleryId);

    /// <summary>Gets all photos of <paramref name="galleryId"/> ordered by <see cref="GalleryPhoto.SortOrder"/> and time added.</summary>
    Task<List<GalleryPhoto>> GetPhotosAsync(Guid galleryId);

    /// <summary>Gets one photo by its identifier, or <c>null</c> if none exists.</summary>
    Task<GalleryPhoto?> GetPhotoAsync(Guid photoId);

    /// <summary>Gets all stored gallery photos ordered by <see cref="GalleryPhoto.SortOrder"/> and time added.</summary>
    Task<List<GalleryPhoto>> GetAllPhotosAsync();

    /// <summary>Inserts or updates one photo.</summary>
    Task SavePhotoAsync(GalleryPhoto photo);

    /// <summary>Inserts or updates multiple photos in a single transaction.</summary>
    Task SavePhotosAsync(IEnumerable<GalleryPhoto> photos);

    /// <summary>Deletes one photo record.</summary>
    Task DeletePhotoAsync(Guid photoId);
}
