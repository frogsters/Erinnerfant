using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Metrics;

/// <summary>All curves of the admin dashboard for one period (issue #32).</summary>
/// <param name="Range">The period.</param>
/// <param name="BucketSize">The size of one point.</param>
/// <param name="Series">One curve per <see cref="MetricKind"/>, in its order.</param>
public sealed record AdminMetricsReport(MetricRange Range, MetricBucketSize BucketSize, IReadOnlyList<MetricSeries> Series)
{
    /// <summary>Gets the running score curve of every cognitive dimension played (issue #84).</summary>
    public IReadOnlyDictionary<CognitiveDimension, MetricSeries> Dimensions { get; init; } = new Dictionary<CognitiveDimension, MetricSeries>();

    /// <summary>Gets a value indicating whether any history exists in the period.</summary>
    public bool HasData => Series.Any(s => s.Kind != MetricKind.Activity && s.HasData);

    /// <summary>Gets the curve of <paramref name="kind"/>.</summary>
    public MetricSeries For(MetricKind kind) => Series.Single(s => s.Kind == kind);
}
