namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// One-time idempotent backfill that populates the knowledge database from existing local records after an upgrade (issue #139).
/// </summary>
public interface IKnowledgeBackfillService
{
    /// <summary>Runs the backfill once if it has not completed yet.</summary>
    Task RunIfNeededAsync(CancellationToken cancellationToken = default);
}
