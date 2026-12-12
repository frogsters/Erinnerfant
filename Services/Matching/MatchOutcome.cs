namespace Erinnerfant.Services.Matching;

/// <summary>
/// The result of matching a spoken or typed answer (issue #35). <see cref="Unknown"/> inputs are discarded: the caller
/// treats them as a wrong answer and tells the player calmly that the answer was not recognized.
/// </summary>
public enum MatchOutcome
{
    /// <summary>The input clearly names an accepted answer (or the expected yes/no).</summary>
    Matched,

    /// <summary>The input clearly names another answer, negates the accepted one or says the opposite yes/no.</summary>
    Rejected,

    /// <summary>"unbekannt": the input could not be matched clearly; it is discarded and counts as wrong.</summary>
    Unknown
}
