namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The figures of a round relative to the reference values of its level (issue #57), so results stay comparable across
/// games and levels: a good value is close to 1.0 and lower means faster, fewer moves or more precise.
/// </summary>
/// <param name="Moves">The moves divided by the fewest the level needs, or <c>null</c> without a move reference.</param>
/// <param name="Time">The time divided by the level's reference time, or <c>null</c> without a time reference.</param>
/// <param name="Deviation">The deviation divided by the level's tolerance, or <c>null</c> without a tolerance.</param>
public sealed record QuizRelativeValues(double? Moves = null, double? Time = null, double? Deviation = null)
{
    /// <summary>The decimals relative values are stored with.</summary>
    public const int Decimals = 2;

    /// <summary>Gets the ratio of <paramref name="actual"/> to <paramref name="reference"/>, or <c>null</c> without a positive reference.</summary>
    /// <param name="actual">The figure of the round.</param>
    /// <param name="reference">The reference value of the level.</param>
    public static double? Ratio(double? actual, double reference) =>
        actual is { } value && reference > 0 && value >= 0 ? Math.Round(value / reference, Decimals) : null;

    /// <summary>Gets the ratio of two durations, or <c>null</c> without a positive reference.</summary>
    /// <param name="actual">The time of the round.</param>
    /// <param name="reference">The reference time of the level.</param>
    public static double? Ratio(TimeSpan? actual, TimeSpan reference) => Ratio(actual?.TotalSeconds, reference.TotalSeconds);
}
