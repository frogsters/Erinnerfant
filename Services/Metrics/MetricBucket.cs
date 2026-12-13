namespace Erinnerfant.Services.Metrics;

/// <summary>One point of a curve: a period of local days and its value (issue #32).</summary>
/// <param name="Start">First day, inclusive.</param>
/// <param name="End">Last day, inclusive.</param>
/// <param name="Value">The value of the period.</param>
/// <param name="HasValue">Whether the period has data; a derived figure without data is a gap, not 0 (issue #84).</param>
public sealed record MetricBucket(DateOnly Start, DateOnly End, double Value, bool HasValue = true)
{
    /// <summary>Gets the value, or <c>null</c> for a gap.</summary>
    public double? ValueOrGap => HasValue ? Value : null;

    /// <summary>Gets the number of days of the period.</summary>
    public int Days => End.DayNumber - Start.DayNumber + 1;
}
