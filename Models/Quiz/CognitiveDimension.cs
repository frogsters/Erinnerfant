namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Cognitive dimension a score belongs to (issue #26); stored as a number, so existing values must never change.
/// </summary>
public enum CognitiveDimension
{
    /// <summary>Reaction and processing speed, e.g. how quickly a heard tone sequence is tapped back (issue #46).</summary>
    Reaction = 0,

    /// <summary>Short-term memory.</summary>
    ShortTermMemory = 1,

    /// <summary>Long-term memory.</summary>
    LongTermMemory = 2,

    /// <summary>Spatial orientation, e.g. placing puzzle pieces.</summary>
    SpatialOrientation = 3,

    /// <summary>Executive control: inhibiting the automatic reading, e.g. in the Stroop test (issue #45).</summary>
    ExecutiveControl = 4,

    /// <summary>Auditory working memory: keeping a heard sequence in mind, e.g. in "Klangfolge" (issue #46).</summary>
    AuditoryWorkingMemory = 5,

    /// <summary>Fine motor skills, planning and visual-spatial drawing, e.g. tracing a template in "Malstunde" (issue #48).</summary>
    FineMotor = 6
}
