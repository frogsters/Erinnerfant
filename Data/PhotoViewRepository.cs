using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IPhotoViewRepository"/> (issue #141).
/// </summary>
public sealed class PhotoViewRepository : IPhotoViewRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoViewRepository"/> class.
    /// </summary>
    public PhotoViewRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<PhotoViewRecord?> GetAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<PhotoViewRecord>().Where(r => r.PhotoId == photoId).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PhotoViewRecord>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<PhotoViewRecord>().ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(PhotoViewRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(record).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SetExcludedFromRiddleAsync(Guid photoId, bool isExcluded, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var record = await db.Table<PhotoViewRecord>().Where(r => r.PhotoId == photoId).FirstOrDefaultAsync().ConfigureAwait(false)
            ?? new PhotoViewRecord { PhotoId = photoId };
        record.IsExcludedFromRiddle = isExcluded;
        await db.InsertOrReplaceAsync(record).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.DeleteAsync<PhotoViewRecord>(photoId).ConfigureAwait(false);
    }
}
