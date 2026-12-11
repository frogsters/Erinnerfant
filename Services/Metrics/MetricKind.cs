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
    Activity
}
