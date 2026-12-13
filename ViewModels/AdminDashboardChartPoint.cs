namespace Erinnerfant.ViewModels;

/// <summary>One point of a curve on the admin dashboard (issue #32).</summary>
/// <param name="Label">Short label of the period, e.g. "11.12." or "Dez. 26".</param>
/// <param name="Value">The value of the period, or <c>null</c> for a gap (issue #84).</param>
public sealed record AdminDashboardChartPoint(string Label, double? Value);

/// <summary>
/// One curve of the admin chart (issue #84): its color resource, the axis it is drawn against and one value per point,
/// <c>null</c> for a gap.
/// </summary>
/// <param name="ColorKey">Resource key of the curve color, see <c>MetricColors.Key</c>.</param>
/// <param name="Values">The values, oldest first, in the unit of its axis.</param>
/// <param name="UsesRightAxis">Whether the curve belongs to the right axis (issue #94); otherwise to the left one.</param>
public sealed record MetricChartSeries(string ColorKey, IReadOnlyList<double?> Values, bool UsesRightAxis = false);

/// <summary>One value axis of the admin chart (issue #94).</summary>
/// <param name="Unit">The unit written above the axis, e.g. "Punkte" or "%".</param>
/// <param name="Maximum">The top of the axis, or <c>null</c> to round the largest value of its curves up.</param>
public sealed record MetricChartAxis(string Unit, double? Maximum);
