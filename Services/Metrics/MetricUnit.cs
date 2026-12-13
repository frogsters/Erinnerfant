namespace Erinnerfant.Services.Metrics;

/// <summary>The unit of a key figure; the diagram has one axis per unit and shows at most two units at once (issue #94).</summary>
public enum MetricUnit
{
    /// <summary>A score from 0 to 100.</summary>
    Points,

    /// <summary>A share from 0 to 100 percent.</summary>
    Percent,

    /// <summary>A number of events.</summary>
    Count,

    /// <summary>Minutes of play time.</summary>
    Minutes
}

/// <summary>The unit of every <see cref="MetricKind"/>.</summary>
public static class MetricUnits
{
    /// <summary>Gets the unit of a key figure.</summary>
    public static MetricUnit Of(MetricKind kind) => kind switch
    {
        MetricKind.CognitiveScore => MetricUnit.Points,
        MetricKind.Calls or MetricKind.Places or MetricKind.Diary => MetricUnit.Count,
        MetricKind.GameMinutes => MetricUnit.Minutes,
        _ => MetricUnit.Percent
    };

    /// <summary>Gets a value indicating whether the unit has the fixed scale 0–100.</summary>
    public static bool IsBounded(MetricUnit unit) => unit is MetricUnit.Points or MetricUnit.Percent;
}
