namespace Erinnerfant.ViewModels;

/// <summary>One point of a curve on the admin dashboard (issue #32).</summary>
/// <param name="Label">Short label of the period, e.g. "11.12." or "Dez. 26".</param>
/// <param name="Value">The value of the period, or <c>null</c> for a gap (issue #84).</param>
public sealed record AdminDashboardChartPoint(string Label, double? Value);

/// <summary>
/// One curve of the admin chart (issue #84): its color resource and one value per point, <c>null</c> for a gap.
/// </summary>
/// <param name="ColorKey">Resource key of the curve color, see <c>MetricColors.Key</c>.</param>
/// <param name="Values">The values, oldest first, already on the chart scale.</param>
public sealed record MetricChartSeries(string ColorKey, IReadOnlyList<double?> Values);
