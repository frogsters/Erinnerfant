namespace Erinnerfant.Services.Features;

/// <summary>
/// Stable keys of the feature packages; stored in the database, so existing values must never change.
/// </summary>
public static class FeaturePackageNames
{
    /// <summary>Daily functions: log, appointments, lists and speech input ("Basis").</summary>
    public const string Base = "Base";

    /// <summary>Memory training: checked list entries in the diary, later the quizzes ("Gedächtnis-Plus").</summary>
    public const string MemoryPlus = "MemoryPlus";

    /// <summary>Family functions such as the shared device calendar, call notes, places and contact groups ("Familie").</summary>
    public const string Family = "Family";

    /// <summary>Silent AI helpers, planned as a monthly flat-rate package ("KI-Helfer"); off by default.</summary>
    public const string AiHelper = "AiHelper";
}
