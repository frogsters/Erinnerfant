namespace Erinnerfant.Models.Knowledge;

/// <summary>
/// Filter criteria for querying the local knowledge database (issue #139).
/// </summary>
/// <param name="Source">Optional module filter.</param>
/// <param name="Type">Optional entry type filter.</param>
/// <param name="FromUtc">Optional inclusive lower bound on <see cref="KnowledgeEntry.OccurredAtUtc"/>.</param>
/// <param name="ToUtc">Optional inclusive upper bound on <see cref="KnowledgeEntry.OccurredAtUtc"/>.</param>
/// <param name="ActiveAtUtc">When set, excludes entries with <see cref="KnowledgeEntry.ExpiresAtUtc"/> at or before this time.</param>
/// <param name="Limit">Optional maximum number of entries returned (newest first).</param>
public sealed record KnowledgeQuery(
    KnowledgeSourceKind? Source = null,
    KnowledgeEntryType? Type = null,
    DateTime? FromUtc = null,
    DateTime? ToUtc = null,
    DateTime? ActiveAtUtc = null,
    int? Limit = null);
