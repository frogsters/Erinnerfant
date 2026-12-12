using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Stores the silent round records of the "Durchgerüttelt" (issue #35).</summary>
public interface IDiceQuizRoundRepository
{
    /// <summary>Adds a round record.</summary>
    Task AddAsync(DiceQuizRoundRecord record);

    /// <summary>Gets the latest round records, newest first.</summary>
    Task<IReadOnlyList<DiceQuizRoundRecord>> GetRecentAsync(int count);
}
