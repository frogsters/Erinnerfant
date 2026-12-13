using Erinnerfant.Services.Metrics;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// The two sections of the admin key figures (issue #83): the game figures and the training figures of everyday
/// activity. The section travels to the key figure page as a navigation parameter.
/// </summary>
public static class AdminMetricsSections
{
    /// <summary>Query key carrying the section to the key figure page.</summary>
    public const string QueryKey = "section";

    /// <summary>Game figures: play time and the games' performance relative to their level.</summary>
    public const string Games = "games";

    /// <summary>Training figures: overall activity, calls, places and diary entries.</summary>
    public const string Training = "training";

    /// <summary>Gets the key figures of a section, in display order.</summary>
    /// <param name="section">A section identifier; unknown values give every key figure.</param>
    public static IReadOnlyList<MetricKind> MetricsOf(string? section) => section switch
    {
        Games => [MetricKind.GameMinutes],
        Training => [MetricKind.Activity, MetricKind.Calls, MetricKind.Places, MetricKind.Diary],
        _ => [MetricKind.Activity, MetricKind.Calls, MetricKind.Places, MetricKind.Diary, MetricKind.GameMinutes],
    };

    /// <summary>Gets a value indicating whether the section shows the games' relative performance.</summary>
    /// <param name="section">A section identifier; unknown values show it.</param>
    public static bool ShowsRelativePerformance(string? section) => section != Training;

    /// <summary>Creates the navigation parameters that open the key figure page on <paramref name="section"/>.</summary>
    /// <param name="section">The section identifier.</param>
    public static IReadOnlyDictionary<string, object> Query(string section) =>
        new Dictionary<string, object> { [QueryKey] = section };
}
