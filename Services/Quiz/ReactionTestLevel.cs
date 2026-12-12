namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The fixed parameters of one "Blitzschnell" level (issue #47). A level number always stands for exactly these
/// parameters and the same trial sequence, so reaction times stay comparable over weeks (issue #26).
/// </summary>
/// <param name="Level">The level number, from 1 to <see cref="ReactionTestLevelCatalog.MaxLevel"/>.</param>
/// <param name="TrialCount">The number of red fields of one round.</param>
/// <param name="TargetSize">The diameter of the red field as a share of the shorter side of the board.</param>
/// <param name="MinWait">The shortest wait before the red field appears.</param>
/// <param name="MaxWait">The longest wait before the red field appears.</param>
/// <param name="DistractorCount">The trials with a short yellow flash during the wait.</param>
/// <param name="FlashDuration">How long a yellow flash stays visible.</param>
/// <param name="ResponseWindow">How long the red field waits for a tap.</param>
/// <param name="MovesTarget">Whether the red field appears at changing places instead of the middle.</param>
/// <param name="ReferenceReactionTime">The reaction time of a confident player; faster taps get the full speed share.</param>
public sealed record ReactionTestLevel(
    int Level,
    int TrialCount,
    double TargetSize,
    TimeSpan MinWait,
    TimeSpan MaxWait,
    int DistractorCount,
    TimeSpan FlashDuration,
    TimeSpan ResponseWindow,
    bool MovesTarget,
    TimeSpan ReferenceReactionTime)
{
    /// <summary>Gets a value indicating whether yellow flashes appear before some red fields.</summary>
    public bool HasDistractors => DistractorCount > 0;
}
