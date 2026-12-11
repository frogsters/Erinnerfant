using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IScoreRepository"/>.
/// </summary>
public sealed class ScoreRepository : IScoreRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoreRepository"/> class.
    /// </summary>
    public ScoreRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task AddScoreAsync(ScoreEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(entry).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task AddAbortAsync(GameAbortEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(entry).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ScoreEntry>> GetScoresAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var query = db.Table<ScoreEntry>().Where(s => s.RecordedAtUtc >= fromUtc);
        if (quizType is { } type)
        {
            query = query.Where(s => s.QuizType == type);
        }

        if (!includeExcluded)
        {
            query = query.Where(s => !s.IsExcludedFromScoring);
        }

        return await query.OrderBy(s => s.RecordedAtUtc).ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ScoreEntry>> GetLatestScoresAsync(QuizType quizType, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ScoreEntry>()
            .Where(s => s.QuizType == quizType && !s.IsExcludedFromScoring)
            .OrderByDescending(s => s.RecordedAtUtc)
            .Take(count)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<GameAbortEntry>> GetAbortsAsync(DateTime fromUtc, QuizType? quizType = null, bool includeExcluded = false)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var query = db.Table<GameAbortEntry>().Where(a => a.RecordedAtUtc >= fromUtc);
        if (quizType is { } type)
        {
            query = query.Where(a => a.QuizType == type);
        }

        if (!includeExcluded)
        {
            query = query.Where(a => !a.IsExcludedFromScoring);
        }

        return await query.OrderBy(a => a.RecordedAtUtc).ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> SetScoreExcludedAsync(Guid id, bool isExcluded)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var updated = await db
            .ExecuteAsync($"UPDATE {nameof(ScoreEntry)} SET {nameof(ScoreEntry.IsExcludedFromScoring)} = ? WHERE {nameof(ScoreEntry.Id)} = ?", isExcluded, id)
            .ConfigureAwait(false);
        return updated > 0;
    }
}
