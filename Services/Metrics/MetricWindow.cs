namespace Erinnerfant.Services.Metrics;

/// <summary>
/// The length in days of the sliding window the score per cognitive dimension and the profile stability look back over
/// (issue #94); the value of each member is its number of days.
/// </summary>
public enum MetricWindow
{
    /// <summary>The last 30 days.</summary>
    Days30 = 30,

    /// <summary>The last 90 days.</summary>
    Days90 = 90,

    /// <summary>The last 365 days.</summary>
    Days365 = 365
}
