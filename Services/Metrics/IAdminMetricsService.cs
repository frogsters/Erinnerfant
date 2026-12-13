namespace Erinnerfant.Services.Metrics;

/// <summary>Reads the history of the key figures for the admin dashboard (issue #32).</summary>
public interface IAdminMetricsService
{
    /// <summary>Gets the curves of <paramref name="range"/> ending today.</summary>
    /// <param name="range">The period.</param>
    /// <param name="window">The window of the score per dimension and the profile stability (issue #94).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<AdminMetricsReport> GetReportAsync(MetricRange range, MetricWindow window = MetricWindow.Days30, CancellationToken cancellationToken = default);

    /// <summary>Gets the mean relative values of every game played in <paramref name="range"/> (issue #57).</summary>
    /// <param name="range">The period.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<IReadOnlyList<GameRelativePerformance>> GetRelativePerformanceAsync(MetricRange range, CancellationToken cancellationToken = default);

    /// <summary>Compares the rounds of a period with the provisional expected values of the age groups (issue #94).</summary>
    /// <param name="range">The period.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<AgeComparisonReport> GetAgeComparisonAsync(MetricRange range, CancellationToken cancellationToken = default);
}
