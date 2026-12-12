using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>The answer to one "Startampel" task (issue #45).</summary>
/// <param name="Trial">The task.</param>
/// <param name="Chosen">The color tapped, or <c>null</c> when the answer time ran out.</param>
/// <param name="ReactionTime">The time from the word appearing to the tap, or <c>null</c> when the answer time ran out.</param>
public sealed record StroopAnswer(StroopTrial Trial, StroopColor? Chosen, TimeSpan? ReactionTime)
{
    /// <summary>Gets a value indicating whether the ink color was tapped.</summary>
    public bool IsCorrect => Chosen == Trial.Ink;

    /// <summary>Gets a value indicating whether the answer time ran out.</summary>
    public bool IsTimeout => Chosen is null;
}
