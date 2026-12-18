using Erinnerfant.Models.Knowledge;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IKnowledgeRepository"/> (issue #139).
/// </summary>
public sealed class KnowledgeRepository : IKnowledgeRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="KnowledgeRepository"/> class.
    /// </summary>
    public KnowledgeRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task UpsertAsync(KnowledgeEntry entry, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entry);
        cancellationToken.ThrowIfCancellationRequested();

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var existing = await db.Table<KnowledgeEntry>()
            .Where(e => e.Source == entry.Source && e.SourceEntityId == entry.SourceEntityId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);

        if (existing is null)
        {
            if (entry.Id == Guid.Empty)
            {
                entry.Id = Guid.NewGuid();
            }

            await db.InsertAsync(entry).ConfigureAwait(false);
            return;
        }

        existing.Type = entry.Type;
        existing.Content = entry.Content;
        existing.OccurredAtUtc = entry.OccurredAtUtc;
        existing.UpdatedAtUtc = entry.UpdatedAtUtc;
        existing.ExpiresAtUtc = entry.ExpiresAtUtc;
        existing.ContextJson = entry.ContextJson;
        await db.UpdateAsync(existing).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<KnowledgeEntry?> GetBySourceAsync(KnowledgeSourceKind source, Guid sourceEntityId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<KnowledgeEntry>()
            .Where(e => e.Source == source && e.SourceEntityId == sourceEntityId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<KnowledgeEntry>> QueryAsync(KnowledgeQuery? query = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var items = await db.Table<KnowledgeEntry>().ToListAsync().ConfigureAwait(false);

        IEnumerable<KnowledgeEntry> filtered = items;
        if (query is not null)
        {
            if (query.Source.HasValue)
            {
                filtered = filtered.Where(e => e.Source == query.Source.Value);
            }

            if (query.Type.HasValue)
            {
                filtered = filtered.Where(e => e.Type == query.Type.Value);
            }

            if (query.FromUtc.HasValue)
            {
                filtered = filtered.Where(e => e.OccurredAtUtc.HasValue && e.OccurredAtUtc.Value >= query.FromUtc.Value);
            }

            if (query.ToUtc.HasValue)
            {
                filtered = filtered.Where(e => e.OccurredAtUtc.HasValue && e.OccurredAtUtc.Value <= query.ToUtc.Value);
            }

            if (query.ActiveAtUtc.HasValue)
            {
                var at = query.ActiveAtUtc.Value;
                filtered = filtered.Where(e => !e.ExpiresAtUtc.HasValue || e.ExpiresAtUtc.Value > at);
            }
        }

        filtered = filtered.OrderByDescending(e => e.OccurredAtUtc ?? e.UpdatedAtUtc).ThenByDescending(e => e.UpdatedAtUtc);

        if (query?.Limit is > 0)
        {
            filtered = filtered.Take(query.Limit.Value);
        }

        return filtered.ToList();
    }

    /// <inheritdoc />
    public async Task<int> DeleteBySourceAsync(KnowledgeSourceKind source, Guid sourceEntityId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.ExecuteAsync(
            $"DELETE FROM {nameof(KnowledgeEntry)} WHERE {nameof(KnowledgeEntry.Source)} = ? AND {nameof(KnowledgeEntry.SourceEntityId)} = ?",
            (int)source,
            sourceEntityId).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> DeleteBySourceAsync(KnowledgeSourceKind source, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.ExecuteAsync(
            $"DELETE FROM {nameof(KnowledgeEntry)} WHERE {nameof(KnowledgeEntry.Source)} = ?",
            (int)source).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.ExecuteAsync(
            $"DELETE FROM {nameof(KnowledgeEntry)} WHERE {nameof(KnowledgeEntry.ExpiresAtUtc)} IS NOT NULL AND {nameof(KnowledgeEntry.ExpiresAtUtc)} <= ?",
            nowUtc).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.DeleteAllAsync<KnowledgeEntry>().ConfigureAwait(false);
    }
}
