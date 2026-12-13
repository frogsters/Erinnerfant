namespace Erinnerfant.Services.Metrics;

/// <summary>The key figures of the admin dashboard (issue #32).</summary>
public enum MetricKind
{
    /// <summary>Conversations with known contacts.</summary>
    Calls,

    /// <summary>Visits of recognized places and plausible trips.</summary>
    Places,

    /// <summary>Documented diary entries.</summary>
    Diary,

    /// <summary>Minutes spent playing; results never count.</summary>
    GameMinutes,

    /// <summary>Overall activity in percent, fed like the elephant of issue #31.</summary>
    Activity,

    /// <summary>Running score of the cognitive dimensions from 0 to 100, derived like the adaptive engine (issue #84).</summary>
    CognitiveScore,

    /// <summary>Share of repeated profile answers agreeing with the earlier one, in percent (issue #84).</summary>
    ProfileStability,

    /// <summary>Recall with many intermediate questions relative to few, in percent (issue #84).</summary>
    DistractionResistance,

    /// <summary>How close the best round of each game came to the personal best so far, in percent (issue #84).</summary>
    PersonalBest,

    /// <summary>How close the average round of each game came to the personal best so far, in percent (issue #94).</summary>
    PersonalBestAverage
}
