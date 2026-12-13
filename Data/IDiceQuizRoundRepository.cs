using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Stores the silent round records of the "Durchgerüttelt" (issue #35).</summary>
public interface IDiceQuizRoundRepository
{
    /// <summary>Adds a round record.</summary>
    Task AddAsync(DiceQuizRoundRecord record);

    /// <summary>Gets the latest round records, newest first.</summary>
    Task<IReadOnlyList<DiceQuizRoundRecord>> GetRecentAsync(int count);

    /// <summary>Gets the rounds recorded at or after <paramref name="fromUtc"/>, oldest first (issue #84).</summary>
    Task<IReadOnlyList<DiceQuizRoundRecord>> GetSinceAsync(DateTime fromUtc);
}
