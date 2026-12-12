using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Default <see cref="IProfileAnswerRepository"/> on SQLite.</summary>
public sealed class ProfileAnswerRepository : IProfileAnswerRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProfileAnswerRepository"/> class.
    /// </summary>
    public ProfileAnswerRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task AddAsync(ProfileAnswerRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(record).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProfileAnswerRecord>> GetAllAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var all = await db.Table<ProfileAnswerRecord>().ToListAsync().ConfigureAwait(false);
        return all.OrderByDescending(r => r.AnsweredAtUtc).ToList();
    }

    /// <inheritdoc />
    public async Task<ProfileAnswerRecord?> GetLatestAsync(string questionId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProfileAnswerRecord>()
            .Where(r => r.QuestionId == questionId)
            .OrderByDescending(r => r.AnsweredAtUtc)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, DateTime>> GetLastAnsweredAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var all = await db.Table<ProfileAnswerRecord>().ToListAsync().ConfigureAwait(false);
        return all.GroupBy(r => r.QuestionId, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Max(r => r.AnsweredAtUtc), StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public async Task<(int Compared, int Consistent)> GetStabilityCountsAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var compared = await db.Table<ProfileAnswerRecord>().Where(r => r.IsConsistent != null).ToListAsync().ConfigureAwait(false);
        return (compared.Count, compared.Count(r => r.IsConsistent == true));
    }
}
