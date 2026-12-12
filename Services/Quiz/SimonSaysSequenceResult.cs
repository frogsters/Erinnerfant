namespace Erinnerfant.Services.Quiz;

/// <summary>How the player repeated one sequence of a "Klangfolge" round (issue #46).</summary>
/// <param name="Index">The position of the sequence in the round, starting at 0.</param>
/// <param name="Length">The tones of the sequence.</param>
/// <param name="Attempts">The tries used, 1 or 2.</param>
/// <param name="IsSolved">Whether a try repeated the whole sequence.</param>
/// <param name="CorrectTaps">The longest run of right taps from the start in any try.</param>
/// <param name="AverageTapTime">The mean time per tap of the solved try, or <c>null</c> if not solved.</param>
public sealed record SimonSaysSequenceResult(int Index, int Length, int Attempts, bool IsSolved, int CorrectTaps, TimeSpan? AverageTapTime)
{
    /// <summary>Gets a value indicating whether the first try repeated the whole sequence.</summary>
    public bool IsSolvedAtFirstTry => IsSolved && Attempts == 1;
}
