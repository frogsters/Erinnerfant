namespace Erinnerfant.ViewModels;

/// <summary>One point of a curve on the admin dashboard (issue #32).</summary>
/// <param name="Label">Short label of the period, e.g. "11.12." or "Dez. 26".</param>
/// <param name="Value">The value of the period.</param>
public sealed record AdminDashboardChartPoint(string Label, double Value);
