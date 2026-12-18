namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// Persists lightweight housekeeping timestamps for the knowledge database (issue #139).
/// </summary>
public interface IKnowledgeStateStore
{
    /// <summary>Gets or sets when the daily cleanup last ran, in UTC.</summary>
    DateTime? LastCleanupUtc { get; set; }

    /// <summary>Gets or sets a value indicating whether the one-time backfill for existing installations completed.</summary>
    bool IsBackfillCompleted { get; set; }
}
