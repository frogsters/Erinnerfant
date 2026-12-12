using Erinnerfant.Services.Matching;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The visible score of a "Durchgerüttelt" round (issue #35): the recall hit rate from 0 to 100. Unrecognized answers are
/// discarded and count as no hit; intermediate questions never count.
/// </summary>
public static class DiceQuizScoring
{
    /// <summary>Calculates the score of a recall.</summary>
    public static QuizRoundScore Calculate(ListMatchResult recall)
    {
        ArgumentNullException.ThrowIfNull(recall);
        var accuracy = recall.Outcome == MatchOutcome.Unknown ? 0 : recall.Accuracy;
        return new QuizRoundScore(Math.Round(100 * accuracy, 1), accuracy);
    }
}
