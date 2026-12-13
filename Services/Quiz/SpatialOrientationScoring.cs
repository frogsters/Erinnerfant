namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Calculates the spatial orientation score of a picture puzzle round (issues #26, #27) from 0 to 100: half for the
/// accuracy, 30 % for the move efficiency and 20 % for the speed; efficiency and speed only count for correctly placed
/// pieces, so an unfinished board never scores high.
/// </summary>
public static class SpatialOrientationScoring
{
    /// <summary>The weight of the accuracy.</summary>
    public const double AccuracyWeight = 0.5;

    /// <summary>The weight of the move efficiency.</summary>
    public const double MoveWeight = 0.3;

    /// <summary>The weight of the speed.</summary>
    public const double TimeWeight = 0.2;

    /// <summary>Calculates the score of a round.</summary>
    /// <param name="level">The level of the round.</param>
    /// <param name="correctPieces">The pieces on their own slot without rotation at the end.</param>
    /// <param name="moves">The moves and turns the round took.</param>
    /// <param name="minimumMoves">The fewest moves and turns that solve the shuffled board.</param>
    /// <param name="elapsed">The playing time.</param>
    public static QuizRoundScore Calculate(ImagePuzzleLevel level, int correctPieces, int moves, int minimumMoves, TimeSpan elapsed)
    {
        ArgumentNullException.ThrowIfNull(level);
        ArgumentOutOfRangeException.ThrowIfNegative(correctPieces);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(correctPieces, level.PieceCount);
        ArgumentOutOfRangeException.ThrowIfNegative(moves);
        ArgumentOutOfRangeException.ThrowIfNegative(minimumMoves);

        var accuracy = (double)correctPieces / level.PieceCount;
        var moveEfficiency = moves <= minimumMoves ? 1 : (double)minimumMoves / moves;
        var seconds = Math.Max(elapsed.TotalSeconds, 1);
        var timeEfficiency = Math.Min(1, level.ReferenceTime.TotalSeconds / seconds);
        var score = 100 * accuracy * (AccuracyWeight + (MoveWeight * moveEfficiency) + (TimeWeight * timeEfficiency));
        var relative = new QuizRelativeValues(Moves: QuizRelativeValues.Ratio(moves, minimumMoves), Time: QuizRelativeValues.Ratio(elapsed, level.ReferenceTime));
        return new QuizRoundScore(Math.Round(Math.Clamp(score, 0, 100), 1), accuracy, relative);
    }
}

/// <summary>
/// The score of one quiz round.
/// </summary>
/// <param name="ScoreValue">The score from 0 to 100.</param>
/// <param name="Accuracy">The share of correct answers or pieces, from 0 to 1.</param>
/// <param name="Relative">The round's figures relative to the level's reference values, or <c>null</c> without any (issue #57).</param>
public sealed record QuizRoundScore(double ScoreValue, double Accuracy, QuizRelativeValues? Relative = null);
