namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Calculates the short-term memory score of a "Finde Hugo" round (issues #26, #28) from 0 to 100: 80 % for the
/// precision (the copies found among all turned cards, i.e. how well faces and places were remembered) and 20 % for the
/// search speed. Both only count for the copies found.
/// </summary>
public static class FindHugoScoring
{
    /// <summary>The weight of the precision.</summary>
    public const double PrecisionWeight = 0.8;

    /// <summary>The weight of the search speed.</summary>
    public const double TimeWeight = 0.2;

    /// <summary>Calculates the score of a round.</summary>
    /// <param name="level">The level of the round.</param>
    /// <param name="hits">The copies of the person found.</param>
    /// <param name="misses">The other people turned.</param>
    /// <param name="searchTime">The time from turning the cards face down to the end.</param>
    public static QuizRoundScore Calculate(FindHugoLevel level, int hits, int misses, TimeSpan searchTime)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentOutOfRangeException.ThrowIfNegative(hits);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hits, level.TargetCopies);
        ArgumentOutOfRangeException.ThrowIfNegative(misses);

        var turned = hits + misses;
        var precision = turned == 0 ? 0 : (double)hits / turned;
        var found = (double)hits / level.TargetCopies;
        var seconds = Math.Max(searchTime.TotalSeconds, 1);
        var timeEfficiency = Math.Min(1, level.ReferenceTime.TotalSeconds / seconds);
        var score = 100 * found * ((PrecisionWeight * precision) + (TimeWeight * timeEfficiency));
        var relative = new QuizRelativeValues(
            Moves: QuizRelativeValues.Ratio(turned, level.TargetCopies),
            Time: QuizRelativeValues.Ratio(searchTime, level.ReferenceTime));
        return new QuizRoundScore(Math.Round(Math.Clamp(score, 0, 100), 1), precision, relative);
    }
}
