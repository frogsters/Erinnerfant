namespace Erinnerfant.Services.Quiz;

/// <summary>Calculates the score of an "Erinnerungs-Quiz" round (issue #49): the share of right answers, without time pressure.</summary>
public static class DiaryRecallScoring
{
    /// <summary>Calculates the score from 0 to 100.</summary>
    /// <param name="results">Whether each answer was right.</param>
    public static QuizRoundScore Calculate(IReadOnlyList<bool> results)
    {
        ArgumentNullException.ThrowIfNull(results);
        var accuracy = results.Count == 0 ? 0 : (double)results.Count(r => r) / results.Count;
        return new QuizRoundScore(Math.Round(100 * accuracy, 1), accuracy);
    }
}
