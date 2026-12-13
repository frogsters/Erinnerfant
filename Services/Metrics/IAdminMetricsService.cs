namespace Erinnerfant.Services.Metrics;

/// <summary>Reads the history of the key figures for the admin dashboard (issue #32).</summary>
public interface IAdminMetricsService
{
    /// <summary>Gets the curves of <paramref name="range"/> ending today.</summary>
    /// <param name="range">The period.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<AdminMetricsReport> GetReportAsync(MetricRange range, CancellationToken cancellationToken = default);

    /// <summary>Gets the mean relative values of every game played in <paramref name="range"/> (issue #57).</summary>
    /// <param name="range">The period.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<GameRelativePerformance>> GetRelativePerformanceAsync(MetricRange range, CancellationToken cancellationToken = default);

    /// <summary>Groups the rounds of a period by the player's age next to the provisional age bands (issue #85).</summary>
    /// <param name="range">The period.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<AgeComparisonReport> GetAgeComparisonAsync(MetricRange range, CancellationToken cancellationToken = default);
}
