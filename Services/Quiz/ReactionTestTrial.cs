namespace Erinnerfant.Services.Quiz;

/// <summary>
/// One trial of a "Blitzschnell" round (issue #47): how long the player waits, where the red field appears and the
/// optional yellow flash during the wait. Positions run from 0 to 1 across the free space of the board, 0.5 is the middle.
/// </summary>
/// <param name="Index">The position in the round, starting at 0.</param>
/// <param name="Wait">The time from the start of the trial to the red field.</param>
/// <param name="TargetX">The horizontal position of the red field.</param>
/// <param name="TargetY">The vertical position of the red field.</param>
/// <param name="Flash">The yellow flash during the wait, or <c>null</c>.</param>
public sealed record ReactionTestTrial(int Index, TimeSpan Wait, double TargetX, double TargetY, ReactionTestFlash? Flash)
{
    /// <summary>Gets a value indicating whether a yellow flash appears before the red field.</summary>
    public bool HasFlash => Flash is not null;
}

/// <summary>A short yellow flash before the red field of "Blitzschnell" (issue #47) that must not be tapped.</summary>
/// <param name="Offset">The time from the start of the trial to the flash.</param>
/// <param name="X">The horizontal position of the flash.</param>
/// <param name="Y">The vertical position of the flash.</param>
public sealed record ReactionTestFlash(TimeSpan Offset, double X, double Y);
