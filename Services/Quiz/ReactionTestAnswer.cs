namespace Erinnerfant.Services.Quiz;

/// <summary>The outcome of one "Blitzschnell" trial (issue #47).</summary>
/// <param name="Trial">The trial.</param>
/// <param name="ReactionTime">The time from the red field appearing to the tap, or <c>null</c> when the time ran out.</param>
public sealed record ReactionTestAnswer(ReactionTestTrial Trial, TimeSpan? ReactionTime)
{
    /// <summary>Gets a value indicating whether the red field was tapped in time.</summary>
    public bool IsHit => ReactionTime is not null;

    /// <summary>Gets a value indicating whether the time ran out.</summary>
    public bool IsTimeout => ReactionTime is null;
}
