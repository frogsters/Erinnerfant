using Erinnerfant.Models.Photos;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite-backed <see cref="IPhotoThumbnailRepository"/>.
/// </summary>
public sealed class PhotoThumbnailRepository : IPhotoThumbnailRepository
{
    /// <summary>Most sources per query, well below the SQLite limit of bound parameters.</summary>
    private const int ChunkSize = 200;

    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoThumbnailRepository"/> class.
    /// </summary>
    public PhotoThumbnailRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, PhotoThumbnail>> GetAsync(IReadOnlyCollection<string> sources)
    {
        ArgumentNullException.ThrowIfNull(sources);
        var result = new Dictionary<string, PhotoThumbnail>(StringComparer.Ordinal);
        if (sources.Count == 0)
        {
            return result;
        }

        var connection = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        foreach (var chunk in sources.Distinct(StringComparer.Ordinal).Chunk(ChunkSize))
        {
            var keys = chunk.ToList();
            var rows = await connection.Table<PhotoThumbnail>().Where(t => keys.Contains(t.Source)).ToListAsync().ConfigureAwait(false);
            foreach (var row in rows)
            {
                result[row.Source] = row;
            }
        }

        return result;
    }

    /// <inheritdoc />
    public async Task SaveAsync(PhotoThumbnail thumbnail)
    {
        ArgumentNullException.ThrowIfNull(thumbnail);
        var connection = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await connection.InsertOrReplaceAsync(thumbnail).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(string source)
    {
        var connection = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await connection.DeleteAsync<PhotoThumbnail>(source).ConfigureAwait(false);
    }
}
