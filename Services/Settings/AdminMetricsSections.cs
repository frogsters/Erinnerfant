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

    /// <summary>
    /// Game figures: play time, the games' performance relative to their level and the cognitive figures derived from the
    /// game results (issue #84).
    /// </summary>
    public const string Games = "games";

    /// <summary>Training figures: overall activity, calls, places and diary entries.</summary>
    public const string Training = "training";

    /// <summary>Gets the key figures of a section, in display order.</summary>
    /// <param name="section">A section identifier; unknown values give every key figure.</param>
    public static IReadOnlyList<MetricKind> MetricsOf(string? section) => section switch
    {
        Games => [MetricKind.GameMinutes, MetricKind.CognitiveScore, MetricKind.PersonalBest, MetricKind.PersonalBestAverage, MetricKind.ProfileStability, MetricKind.DistractionResistance],
        Training => [MetricKind.Activity, MetricKind.Calls, MetricKind.Places, MetricKind.Diary],
        _ => [.. MetricsOf(Training), .. MetricsOf(Games)],
    };

    /// <summary>Gets a value indicating whether the section shows the games' relative performance.</summary>
    /// <param name="section">A section identifier; unknown values show it.</param>
    public static bool ShowsRelativePerformance(string? section) => section != Training;

    /// <summary>Creates the navigation parameters that open the key figure page on <paramref name="section"/>.</summary>
    /// <param name="section">The section identifier.</param>
    public static IReadOnlyDictionary<string, object> Query(string section) =>
        new Dictionary<string, object> { [QueryKey] = section };
}
