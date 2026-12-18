using Erinnerfant.Models.Knowledge;

namespace Erinnerfant.Data;

/// <summary>
/// Persists runtime <see cref="KnowledgeEntry"/> records in the local SQLite database (issue #139).
/// </summary>
public interface IKnowledgeRepository
{
    /// <summary>Inserts a new entry or updates the existing entry matching <c>(Source, SourceEntityId)</c>.</summary>
    Task UpsertAsync(KnowledgeEntry entry, CancellationToken cancellationToken = default);

    /// <summary>Gets the entry for a specific source object, or <c>null</c> if none exists.</summary>
    Task<KnowledgeEntry?> GetBySourceAsync(KnowledgeSourceKind source, Guid sourceEntityId, CancellationToken cancellationToken = default);

    /// <summary>Queries entries matching <paramref name="query"/>, ordered newest first.</summary>
    Task<IReadOnlyList<KnowledgeEntry>> QueryAsync(KnowledgeQuery? query = null, CancellationToken cancellationToken = default);

    /// <summary>Deletes the entry owned by the given source object, if present.</summary>
    Task<int> DeleteBySourceAsync(KnowledgeSourceKind source, Guid sourceEntityId, CancellationToken cancellationToken = default);

    /// <summary>Deletes all entries belonging to <paramref name="source"/>.</summary>
    Task<int> DeleteBySourceAsync(KnowledgeSourceKind source, CancellationToken cancellationToken = default);

    /// <summary>Deletes all entries whose <see cref="KnowledgeEntry.ExpiresAtUtc"/> is at or before <paramref name="nowUtc"/>.</summary>
    Task<int> DeleteExpiredAsync(DateTime nowUtc, CancellationToken cancellationToken = default);

    /// <summary>Deletes all entries in the knowledge database.</summary>
    Task<int> DeleteAllAsync(CancellationToken cancellationToken = default);
}
