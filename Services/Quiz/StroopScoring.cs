namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Calculates the executive-control score of a "Startampel" round (issues #26, #45) from 0 to 100: 75 % for the
/// precision, in which incongruent words count twice because they need the inhibition, and 25 % for the reaction speed
/// of the right answers.
/// </summary>
public static class StroopScoring
{
    /// <summary>The weight of the precision.</summary>
    public const double PrecisionWeight = 0.75;

    /// <summary>The weight of the reaction speed.</summary>
    public const double SpeedWeight = 0.25;

    /// <summary>How much more an incongruent word counts than a congruent one.</summary>
    public const double IncongruentWeight = 2;

    /// <summary>Calculates the score of a round.</summary>
    /// <param name="level">The level of the round.</param>
    /// <param name="answers">One answer per task of the round.</param>
    /// <exception cref="ArgumentException">The answers do not cover the round.</exception>
    public static QuizRoundScore Calculate(StroopLevel level, IReadOnlyList<StroopAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(answers);
        if (answers.Count != level.TrialCount)
        {
            throw new ArgumentException("Every task of the round needs one answer.", nameof(answers));
        }

        var summary = Summarize(answers);
        double Weight(StroopAnswer a) => a.Trial.IsCongruent ? 1 : IncongruentWeight;
        var precision = answers.Where(a => a.IsCorrect).Sum(Weight) / answers.Sum(Weight);
        var speed = summary.AverageReactionTime is { } average
            ? Math.Min(1, level.ReferenceReactionTime.TotalSeconds / Math.Max(average.TotalSeconds, 0.1))
            : 0;
        var score = 100 * ((PrecisionWeight * precision) + (SpeedWeight * speed * summary.Accuracy));
        var relative = new QuizRelativeValues(Time: QuizRelativeValues.Ratio(summary.AverageReactionTime, level.ReferenceReactionTime));
        return new QuizRoundScore(Math.Round(Math.Clamp(score, 0, 100), 1), summary.Accuracy, relative);
    }

    /// <summary>Summarizes the answers of a round for the result screen.</summary>
    /// <param name="answers">The answers.</param>
    public static StroopRoundSummary Summarize(IReadOnlyList<StroopAnswer> answers)
    {
        ArgumentNullException.ThrowIfNull(answers);
        var correct = answers.Where(a => a.IsCorrect).ToList();
        TimeSpan? average = correct.Count == 0
            ? null
            : TimeSpan.FromTicks((long)correct.Average(a => a.ReactionTime!.Value.Ticks));
        return new StroopRoundSummary(correct.Count, answers.Count, answers.Count(a => a.IsTimeout), average);
    }
}

/// <summary>The figures of a finished "Startampel" round.</summary>
/// <param name="Correct">The right answers.</param>
/// <param name="Total">The tasks.</param>
/// <param name="Timeouts">The tasks whose answer time ran out.</param>
/// <param name="AverageReactionTime">The mean reaction time of the right answers, or <c>null</c> without any.</param>
public sealed record StroopRoundSummary(int Correct, int Total, int Timeouts, TimeSpan? AverageReactionTime)
{
    /// <summary>Gets the share of right answers from 0 to 1.</summary>
    public double Accuracy => Total == 0 ? 0 : (double)Correct / Total;
}
