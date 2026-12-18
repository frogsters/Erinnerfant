using Erinnerfant.Models.Galleries;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IGalleryPhotoTagRepository"/> (issue #140).
/// </summary>
public sealed class GalleryPhotoTagRepository : IGalleryPhotoTagRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="GalleryPhotoTagRepository"/> class.
    /// </summary>
    public GalleryPhotoTagRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GalleryPhotoTag>> GetTagsForPhotoAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var items = await db.Table<GalleryPhotoTag>().Where(t => t.PhotoId == photoId).ToListAsync().ConfigureAwait(false);
        return items.OrderBy(t => t.Kind).ThenBy(t => t.Label, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GalleryPhotoTag>> GetAllTagsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var items = await db.Table<GalleryPhotoTag>().ToListAsync().ConfigureAwait(false);
        return items.OrderBy(t => t.Kind).ThenBy(t => t.Label, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public async Task<GalleryPhotoTag> AddTagAsync(GalleryPhotoTag tag, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(tag);
        cancellationToken.ThrowIfCancellationRequested();

        var normalized = (tag.Label ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Tag label must not be empty.", nameof(tag));
        }

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var existing = await db.Table<GalleryPhotoTag>()
            .Where(t => t.PhotoId == tag.PhotoId && t.Kind == tag.Kind)
            .ToListAsync()
            .ConfigureAwait(false);

        var duplicate = existing.FirstOrDefault(t => string.Equals(t.Label.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
        if (duplicate is not null)
        {
            return duplicate;
        }

        tag.Label = normalized;
        if (tag.Id == Guid.Empty)
        {
            tag.Id = Guid.NewGuid();
        }

        await db.InsertAsync(tag).ConfigureAwait(false);
        return tag;
    }

    /// <inheritdoc />
    public async Task DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.DeleteAsync<GalleryPhotoTag>(tagId).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteTagsForPhotoAsync(Guid photoId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.ExecuteAsync(
            $"DELETE FROM {nameof(GalleryPhotoTag)} WHERE {nameof(GalleryPhotoTag.PhotoId)} = ?",
            photoId).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<GalleryPhotoTag?> GetTagAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<GalleryPhotoTag>().Where(t => t.Id == tagId).FirstOrDefaultAsync().ConfigureAwait(false);
    }
}
