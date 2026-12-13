namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Calculates the reaction score of a "Blitzschnell" round (issues #26, #47) from 0 to 100: 40 % for the fields hit in
/// time and 60 % for the mean reaction time against the level's reference. Taps before the signal or on a yellow flash
/// cost only a few points each, capped, so a hasty start is never punished harshly.
/// </summary>
public static class ReactionTestScoring
{
    /// <summary>The weight of the fields hit in time.</summary>
    public const double PrecisionWeight = 0.4;

    /// <summary>The weight of the reaction speed.</summary>
    public const double SpeedWeight = 0.6;

    /// <summary>The points one early tap costs.</summary>
    public const double EarlyTapPenalty = 2;

    /// <summary>The most points early taps can cost in one round.</summary>
    public const double MaxEarlyTapPenalty = 10;

    /// <summary>Calculates the score of a round.</summary>
    /// <param name="level">The level of the round.</param>
    /// <param name="answers">One answer per trial of the round.</param>
    /// <param name="earlyTaps">The taps before the red field, including taps on a yellow flash.</param>
    /// <exception cref="ArgumentException">The answers do not cover the round.</exception>
    public static QuizRoundScore Calculate(ReactionTestLevel level, IReadOnlyList<ReactionTestAnswer> answers, int earlyTaps)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(answers);
        ArgumentOutOfRangeException.ThrowIfNegative(earlyTaps);
        if (answers.Count != level.TrialCount)
        {
            throw new ArgumentException("Every trial of the round needs one answer.", nameof(answers));
        }

        var summary = Summarize(answers, earlyTaps);
        var speed = summary.AverageReactionTime is { } average
            ? Math.Min(1, level.ReferenceReactionTime.TotalSeconds / Math.Max(average.TotalSeconds, 0.05))
            : 0;
        var penalty = Math.Min(MaxEarlyTapPenalty, EarlyTapPenalty * earlyTaps);
        var score = (100 * ((PrecisionWeight * summary.Accuracy) + (SpeedWeight * speed * summary.Accuracy))) - penalty;
        var relative = new QuizRelativeValues(Time: QuizRelativeValues.Ratio(summary.AverageReactionTime, level.ReferenceReactionTime));
        return new QuizRoundScore(Math.Round(Math.Clamp(score, 0, 100), 1), summary.Accuracy, relative);
    }

    /// <summary>Summarizes the answers of a round for the result screen.</summary>
    /// <param name="answers">The answers.</param>
    /// <param name="earlyTaps">The taps before the red field.</param>
    public static ReactionTestRoundSummary Summarize(IReadOnlyList<ReactionTestAnswer> answers, int earlyTaps)
    {
        ArgumentNullException.ThrowIfNull(answers);
        var times = answers.Where(a => a.IsHit).Select(a => a.ReactionTime!.Value).ToList();
        TimeSpan? average = times.Count == 0 ? null : TimeSpan.FromTicks((long)times.Average(t => t.Ticks));
        TimeSpan? fastest = times.Count == 0 ? null : times.Min();
        return new ReactionTestRoundSummary(times.Count, answers.Count, answers.Count(a => a.IsTimeout), earlyTaps, average, fastest);
    }
}

/// <summary>The figures of a finished "Blitzschnell" round.</summary>
/// <param name="Hits">The red fields tapped in time.</param>
/// <param name="Total">The trials.</param>
/// <param name="Timeouts">The trials whose time ran out.</param>
/// <param name="EarlyTaps">The taps before the red field.</param>
/// <param name="AverageReactionTime">The mean reaction time of the hits, or <c>null</c> without any.</param>
/// <param name="FastestReactionTime">The fastest reaction time, or <c>null</c> without any hit.</param>
public sealed record ReactionTestRoundSummary(int Hits, int Total, int Timeouts, int EarlyTaps, TimeSpan? AverageReactionTime, TimeSpan? FastestReactionTime)
{
    /// <summary>Gets the share of red fields hit in time from 0 to 1.</summary>
    public double Accuracy => Total == 0 ? 0 : (double)Hits / Total;
}
