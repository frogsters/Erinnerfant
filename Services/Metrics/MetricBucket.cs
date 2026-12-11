namespace Erinnerfant.Services.Metrics;

/// <summary>One point of a curve: a period of local days and its value (issue #32).</summary>
/// <param name="Start">First day, inclusive.</param>
/// <param name="End">Last day, inclusive.</param>
/// <param name="Value">The value of the period.</param>
public sealed record MetricBucket(DateOnly Start, DateOnly End, double Value)
{
    /// <summary>Gets the number of days of the period.</summary>
    public int Days => End.DayNumber - Start.DayNumber + 1;
}
