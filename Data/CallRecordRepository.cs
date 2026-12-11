using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="ICallRecordRepository"/>.
/// </summary>
public sealed class CallRecordRepository : ICallRecordRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallRecordRepository"/> class.
    /// </summary>
    public CallRecordRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<CallRecord?> GetAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<CallRecord>().Where(c => c.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<CallRecord?> GetByExternalIdAsync(string externalCallId)
    {
        ArgumentException.ThrowIfNullOrEmpty(externalCallId);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<CallRecord>()
            .Where(c => c.ExternalCallId == externalCallId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, CallRecord>> GetByExternalIdsAsync(IEnumerable<string> externalCallIds)
    {
        ArgumentNullException.ThrowIfNull(externalCallIds);
        // A List, not an array: C# 14 would bind array.Contains to a span overload sqlite-net cannot translate.
        var ids = externalCallIds.Distinct(StringComparer.Ordinal).ToList<string?>();
        if (ids.Count == 0)
        {
            return new Dictionary<string, CallRecord>(StringComparer.Ordinal);
        }

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var records = await db.Table<CallRecord>()
            .Where(c => ids.Contains(c.ExternalCallId))
            .ToListAsync()
            .ConfigureAwait(false);
        return records.ToDictionary(c => c.ExternalCallId!, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CallRecord>> GetSinceAsync(DateTime fromUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<CallRecord>()
            .Where(c => c.TimestampUtc >= fromUtc)
            .OrderBy(c => c.TimestampUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CallRecord>> GetBetweenAsync(DateTime fromUtc, DateTime toUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<CallRecord>()
            .Where(c => c.TimestampUtc >= fromUtc && c.TimestampUtc < toUtc)
            .OrderBy(c => c.TimestampUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<bool> TryAddAsync(CallRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var inserted = await db.InsertAsync(record, "OR IGNORE").ConfigureAwait(false);
        return inserted > 0;
    }

    /// <inheritdoc />
    public async Task SaveAsync(CallRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(record).ConfigureAwait(false);
    }
}
