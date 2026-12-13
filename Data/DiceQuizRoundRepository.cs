using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Default <see cref="IDiceQuizRoundRepository"/> on SQLite.</summary>
public sealed class DiceQuizRoundRepository : IDiceQuizRoundRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizRoundRepository"/> class.
    /// </summary>
    public DiceQuizRoundRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task AddAsync(DiceQuizRoundRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(record).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DiceQuizRoundRecord>> GetRecentAsync(int count)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<DiceQuizRoundRecord>()
            .OrderByDescending(r => r.RecordedAtUtc)
            .Take(count)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DiceQuizRoundRecord>> GetSinceAsync(DateTime fromUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<DiceQuizRoundRecord>()
            .Where(r => r.RecordedAtUtc >= fromUtc)
            .OrderBy(r => r.RecordedAtUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }
}
