namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// Periodically purges expired <see cref="Models.Knowledge.KnowledgeEntry"/> records (at most once per day) (issue #139).
/// </summary>
public interface IKnowledgeCleanupService
{
    /// <summary>Runs the cleanup if at least 24 hours have passed since the last run; returns deleted entry count.</summary>
    Task<int> RunIfDueAsync(CancellationToken cancellationToken = default);

    /// <summary>Runs the cleanup immediately; returns deleted entry count.</summary>
    Task<int> RunAsync(CancellationToken cancellationToken = default);
}
