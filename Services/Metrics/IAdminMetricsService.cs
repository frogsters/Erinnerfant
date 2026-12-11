namespace Erinnerfant.Services.Metrics;

/// <summary>Reads the history of the key figures for the admin dashboard (issue #32).</summary>
public interface IAdminMetricsService
{
    /// <summary>Gets the curves of <paramref name="range"/> ending today.</summary>
    /// <param name="range">The period.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    Task<AdminMetricsReport> GetReportAsync(MetricRange range, CancellationToken cancellationToken = default);
}
