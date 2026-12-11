namespace Erinnerfant.Services.Metrics;

/// <summary>The periods the admin dashboard shows (issue #32).</summary>
public enum MetricRange
{
    /// <summary>The last 7 days, one point per day.</summary>
    SevenDays,

    /// <summary>The last 30 days, one point per day.</summary>
    OneMonth,

    /// <summary>The last 13 weeks, one point per week.</summary>
    ThreeMonths,

    /// <summary>The last 12 months, one point per month.</summary>
    OneYear,

    /// <summary>The last 36 months, one point per month.</summary>
    ThreeYears
}

/// <summary>Size of one point of a curve.</summary>
public enum MetricBucketSize
{
    /// <summary>One day.</summary>
    Day,

    /// <summary>One week from Monday to Sunday.</summary>
    Week,

    /// <summary>One calendar month.</summary>
    Month
}
