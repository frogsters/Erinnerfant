namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Calculates the fine-motor score of a "Malstunde" round (issues #26, #48) from 0 to 100: the traced share of the
/// template, where 90 % already counts as complete, scaled by how much of the drawn line stayed near the template, where
/// 80 % counts as fully precise; a precision of 0 still keeps 40 % of the coverage, so shaky lines are rewarded. Only a
/// drawn line far longer than the template, i.e. scribbling over the sheet, lowers the score.
/// </summary>
public static class DrawingScoring
{
    /// <summary>The coverage that counts as a completely traced template.</summary>
    public const double FullCoverage = 0.9;

    /// <summary>The precision that counts as fully precise.</summary>
    public const double FullPrecision = 0.8;

    /// <summary>The share of the coverage kept regardless of the precision.</summary>
    public const double CoverageBase = 0.4;

    /// <summary>The ratio of drawn to template length up to which retracing and wobbling cost nothing.</summary>
    public const double MaxLengthRatio = 2.5;

    /// <summary>Calculates the score of a round; the accuracy is the share of completely drawn elements.</summary>
    /// <param name="evaluation">The evaluated drawing.</param>
    /// <param name="level">The level of the round, for the deviation relative to its tolerance; <c>null</c> leaves it out.</param>
    public static QuizRoundScore Calculate(DrawingEvaluation evaluation, DrawingLevel? level = null)
    {
        ArgumentNullException.ThrowIfNull(evaluation);
        if (evaluation.IsEmpty || evaluation.Parts.Count == 0)
        {
            return new QuizRoundScore(0, 0);
        }

        var coverage = Math.Min(1, evaluation.Coverage / FullCoverage);
        var precision = Math.Min(1, evaluation.Precision / FullPrecision);
        var restraint = evaluation.LengthRatio <= MaxLengthRatio ? 1 : MaxLengthRatio / evaluation.LengthRatio;
        var score = 100 * coverage * (CoverageBase + ((1 - CoverageBase) * precision)) * restraint;
        var accuracy = (double)evaluation.CompletedParts / evaluation.Parts.Count;
        var relative = level is null ? null : new QuizRelativeValues(Deviation: QuizRelativeValues.Ratio(evaluation.MeanDeviation, level.Tolerance));
        return new QuizRoundScore(Math.Round(Math.Clamp(score, 0, 100), 1), accuracy, relative);
    }
}
