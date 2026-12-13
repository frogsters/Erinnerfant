namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Calculates the score of a "Klangfolge" round (issues #26, #46) from 0 to 100: 75 % for the auditory working memory,
/// in which a sequence solved at the first try counts fully, one solved after the replay counts
/// <see cref="SecondTryCredit"/> and an unsolved one gets a small share for the right taps from its start, and 25 % for
/// the processing speed of the solved tries against <see cref="SimonSaysLevel.ReferenceTapTime"/>.
/// </summary>
public static class SimonSaysScoring
{
    /// <summary>The weight of the auditory working memory.</summary>
    public const double MemoryWeight = 0.75;

    /// <summary>The weight of the processing speed.</summary>
    public const double SpeedWeight = 0.25;

    /// <summary>The credit of a sequence solved after it was played once more.</summary>
    public const double SecondTryCredit = 0.6;

    /// <summary>The highest credit of an unsolved sequence, reached only just before its last tone.</summary>
    public const double PartialCredit = 0.3;

    /// <summary>Calculates the score of a round.</summary>
    /// <param name="level">The level of the round.</param>
    /// <param name="results">One result per sequence of the round.</param>
    /// <exception cref="ArgumentException">The results do not cover the round.</exception>
    public static QuizRoundScore Calculate(SimonSaysLevel level, IReadOnlyList<SimonSaysSequenceResult> results)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentNullException.ThrowIfNull(results);
        if (results.Count != SimonSaysLevel.SequencesPerRound)
        {
            throw new ArgumentException("Every sequence of the round needs one result.", nameof(results));
        }

        var summary = Summarize(results);
        var memory = results.Average(Credit);
        var speed = summary.AverageTapTime is { } average
            ? Math.Min(1, SimonSaysLevel.ReferenceTapTime.TotalSeconds / Math.Max(average.TotalSeconds, 0.1))
            : 0;
        var score = 100 * ((MemoryWeight * memory) + (SpeedWeight * speed * summary.Accuracy));
        var relative = new QuizRelativeValues(Time: QuizRelativeValues.Ratio(summary.AverageTapTime, SimonSaysLevel.ReferenceTapTime));
        return new QuizRoundScore(Math.Round(Math.Clamp(score, 0, 100), 1), summary.Accuracy, relative);
    }

    /// <summary>Summarizes the results of a round for the result screen.</summary>
    /// <param name="results">The results.</param>
    public static SimonSaysRoundSummary Summarize(IReadOnlyList<SimonSaysSequenceResult> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var solved = results.Where(r => r.IsSolved).ToList();
        TimeSpan? average = solved.Count == 0
            ? null
            : TimeSpan.FromTicks((long)solved.Average(r => r.AverageTapTime!.Value.Ticks));
        return new SimonSaysRoundSummary(solved.Count, results.Count, results.Count(r => r.IsSolvedAtFirstTry), average);
    }

    private static double Credit(SimonSaysSequenceResult result) =>
        result.IsSolvedAtFirstTry ? 1
        : result.IsSolved ? SecondTryCredit
        : PartialCredit * result.CorrectTaps / Math.Max(1, result.Length);
}

/// <summary>The figures of a finished "Klangfolge" round.</summary>
/// <param name="Solved">The sequences repeated in full.</param>
/// <param name="Total">The sequences of the round.</param>
/// <param name="SolvedAtFirstTry">The sequences repeated in full at the first try.</param>
/// <param name="AverageTapTime">The mean time per tap of the solved tries, or <c>null</c> without any.</param>
public sealed record SimonSaysRoundSummary(int Solved, int Total, int SolvedAtFirstTry, TimeSpan? AverageTapTime)
{
    /// <summary>Gets the share of solved sequences from 0 to 1.</summary>
    public double Accuracy => Total == 0 ? 0 : (double)Solved / Total;
}
