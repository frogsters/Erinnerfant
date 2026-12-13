namespace Erinnerfant.Services.Metrics;

/// <summary>The curve of one key figure over the chosen period (issue #32).</summary>
/// <param name="Kind">The key figure.</param>
/// <param name="Points">One point per bucket, oldest first.</param>
/// <param name="Total">Sum of the period; for <see cref="MetricKind.Activity"/> the average percentage.</param>
/// <param name="Average">Average per point.</param>
public sealed record MetricSeries(MetricKind Kind, IReadOnlyList<MetricBucket> Points, double Total, double Average)
{
    /// <summary>Gets a value indicating whether any point has a value.</summary>
    public bool HasData => Points.Any(p => p.HasValue && p.Value > 0);
}
