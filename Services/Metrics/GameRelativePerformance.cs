using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Metrics;

/// <summary>
/// The mean relative values (issue #57) of one game's counted rounds in a period, for the admin dashboard: 1.0 matches
/// the reference values of the levels played, lower is faster, needs fewer moves or is more precise.
/// </summary>
/// <param name="QuizType">The game.</param>
/// <param name="Rounds">The counted rounds with at least one relative value.</param>
/// <param name="Moves">The mean relative moves, or <c>null</c> without any.</param>
/// <param name="Time">The mean relative time, or <c>null</c> without any.</param>
/// <param name="Deviation">The mean relative deviation, or <c>null</c> without any.</param>
public sealed record GameRelativePerformance(QuizType QuizType, int Rounds, double? Moves, double? Time, double? Deviation)
{
    /// <summary>
    /// Summarizes the scores per game, in the order of <see cref="QuizType"/>; rounds without relative values, such as
    /// rows stored before issue #57 or games without reference values, are left out.
    /// </summary>
    /// <param name="scores">The counted scores.</param>
    public static IReadOnlyList<GameRelativePerformance> Summarize(IEnumerable<ScoreEntry> scores)
    {
        ArgumentNullException.ThrowIfNull(scores);
        return scores
            .Where(s => s.QuizType != QuizType.None && (s.RelativeMoves is not null || s.RelativeTime is not null || s.RelativeDeviation is not null))
            .GroupBy(s => s.QuizType)
            .OrderBy(g => g.Key)
            .Select(g => new GameRelativePerformance(
                g.Key,
                g.Count(),
                Mean(g.Select(s => s.RelativeMoves)),
                Mean(g.Select(s => s.RelativeTime)),
                Mean(g.Select(s => s.RelativeDeviation))))
            .ToList();
    }

    private static double? Mean(IEnumerable<double?> values)
    {
        var known = values.OfType<double>().ToList();
        return known.Count == 0 ? null : Math.Round(known.Average(), 2);
    }
}
