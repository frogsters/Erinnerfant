namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Cognitive dimension a score belongs to (issue #26); stored as a number, so existing values must never change.
/// </summary>
public enum CognitiveDimension
{
    /// <summary>Reaction speed.</summary>
    Reaction = 0,

    /// <summary>Short-term memory.</summary>
    ShortTermMemory = 1,

    /// <summary>Long-term memory.</summary>
    LongTermMemory = 2,

    /// <summary>Spatial orientation, e.g. placing puzzle pieces.</summary>
    SpatialOrientation = 3
}
