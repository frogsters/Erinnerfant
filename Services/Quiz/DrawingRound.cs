using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>One "Malstunde" round (issue #48): the fixed level and its template, the same in every round of the level.</summary>
/// <param name="Level">The level parameters.</param>
/// <param name="Template">The template to draw.</param>
public sealed record DrawingRound(DrawingLevel Level, DrawingTemplate Template)
{
    /// <summary>Gets the quiz type of every "Malstunde" round.</summary>
    public static QuizType QuizType => QuizType.Drawing;

    /// <summary>Creates the round of a level.</summary>
    /// <param name="level">The level.</param>
    public static DrawingRound Create(DrawingLevel level)
    {
        ArgumentNullException.ThrowIfNull(level);
        return new DrawingRound(level, level.Template);
    }
}
