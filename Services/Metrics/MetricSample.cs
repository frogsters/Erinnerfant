namespace Erinnerfant.Services.Metrics;

/// <summary>One counted activity on a local day, e.g. one call or the minutes of one game round (issue #32).</summary>
/// <param name="Day">The local day.</param>
/// <param name="Kind">The key figure it counts for; never <see cref="MetricKind.Activity"/>, which is derived.</param>
/// <param name="Amount">How much it counts: 1 per call, visit or entry, the minutes of a game round.</param>
public sealed record MetricSample(DateOnly Day, MetricKind Kind, double Amount);
