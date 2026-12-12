using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Default <see cref="IDrawingRoundRepository"/> on SQLite.</summary>
public sealed class DrawingRoundRepository : IDrawingRoundRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DrawingRoundRepository"/> class.
    /// </summary>
    public DrawingRoundRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task AddAsync(DrawingRoundRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(record).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DrawingRoundRecord>> GetRecentAsync(int count)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<DrawingRoundRecord>()
            .OrderByDescending(r => r.RecordedAtUtc)
            .Take(count)
            .ToListAsync()
            .ConfigureAwait(false);
    }
}
