using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>SQLite implementation of <see cref="IPhonebookCacheRepository"/>.</summary>
public sealed class PhonebookCacheRepository : IPhonebookCacheRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhonebookCacheRepository"/> class.
    /// </summary>
    public PhonebookCacheRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<PhonebookCacheState?> GetStateAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<PhonebookCacheState>()
            .Where(s => s.Id == PhonebookCacheState.SingleRowId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PhonebookCacheEntry>> GetAllAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<PhonebookCacheEntry>().ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ReplaceAllAsync(IReadOnlyCollection<PhonebookCacheEntry> entries, PhonebookCacheState state)
    {
        ArgumentNullException.ThrowIfNull(entries);
        ArgumentNullException.ThrowIfNull(state);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            connection.DeleteAll<PhonebookCacheEntry>();
            connection.InsertAll(entries, runInTransaction: false);
            state.Id = PhonebookCacheState.SingleRowId;
            connection.InsertOrReplace(state);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ApplyChangesAsync(
        IReadOnlyCollection<PhonebookCacheEntry> changed,
        IReadOnlyCollection<long> deletedContactIds,
        PhonebookCacheState state)
    {
        ArgumentNullException.ThrowIfNull(changed);
        ArgumentNullException.ThrowIfNull(deletedContactIds);
        ArgumentNullException.ThrowIfNull(state);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var contactId in deletedContactIds)
            {
                connection.Execute($"DELETE FROM {nameof(PhonebookCacheEntry)} WHERE {nameof(PhonebookCacheEntry.ContactId)} = ?", contactId);
            }

            foreach (var entry in changed)
            {
                // A re-aggregated contact may get a new row id under the same lookup key, or the other way round.
                connection.Execute($"DELETE FROM {nameof(PhonebookCacheEntry)} WHERE {nameof(PhonebookCacheEntry.ContactId)} = ?", entry.ContactId);
                connection.InsertOrReplace(entry);
            }

            state.Id = PhonebookCacheState.SingleRowId;
            connection.InsertOrReplace(state);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task ClearAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            connection.DeleteAll<PhonebookCacheEntry>();
            connection.DeleteAll<PhonebookCacheState>();
        }).ConfigureAwait(false);
    }
}
