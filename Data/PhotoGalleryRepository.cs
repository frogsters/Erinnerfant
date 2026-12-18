using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IPhotoGalleryRepository"/> (issue #128).
/// </summary>
public sealed class PhotoGalleryRepository : IPhotoGalleryRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoGalleryRepository"/> class.
    /// </summary>
    public PhotoGalleryRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<List<PhotoGallery>> GetGalleriesAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var items = await db.Table<PhotoGallery>().ToListAsync().ConfigureAwait(false);
        return items.OrderBy(g => g.SortOrder).ThenBy(g => g.CreatedAtUtc).ToList();
    }

    /// <inheritdoc />
    public async Task<PhotoGallery?> GetGalleryAsync(Guid galleryId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<PhotoGallery>().Where(g => g.Id == galleryId).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveGalleryAsync(PhotoGallery gallery)
    {
        ArgumentNullException.ThrowIfNull(gallery);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(gallery).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveGalleriesAsync(IEnumerable<PhotoGallery> galleries)
    {
        ArgumentNullException.ThrowIfNull(galleries);
        var list = galleries.ToList();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var gallery in list)
            {
                connection.InsertOrReplace(gallery);
            }
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteGalleryAsync(Guid galleryId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            connection.Execute($"DELETE FROM {nameof(GalleryPhoto)} WHERE {nameof(GalleryPhoto.GalleryId)} = ?", galleryId);
            connection.Delete<PhotoGallery>(galleryId);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<List<GalleryPhoto>> GetPhotosAsync(Guid galleryId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var items = await db.Table<GalleryPhoto>().Where(p => p.GalleryId == galleryId).ToListAsync().ConfigureAwait(false);
        return items.OrderBy(p => p.SortOrder).ThenBy(p => p.AddedAtUtc).ToList();
    }

    /// <inheritdoc />
    public async Task<GalleryPhoto?> GetPhotoAsync(Guid photoId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<GalleryPhoto>().Where(p => p.Id == photoId).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<List<GalleryPhoto>> GetAllPhotosAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var items = await db.Table<GalleryPhoto>().ToListAsync().ConfigureAwait(false);
        return items.OrderBy(p => p.SortOrder).ThenBy(p => p.AddedAtUtc).ToList();
    }

    /// <inheritdoc />
    public async Task SavePhotoAsync(GalleryPhoto photo)
    {
        ArgumentNullException.ThrowIfNull(photo);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(photo).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SavePhotosAsync(IEnumerable<GalleryPhoto> photos)
    {
        ArgumentNullException.ThrowIfNull(photos);
        var list = photos.ToList();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var photo in list)
            {
                connection.InsertOrReplace(photo);
            }
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeletePhotoAsync(Guid photoId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.DeleteAsync<GalleryPhoto>(photoId).ConfigureAwait(false);
    }
}
