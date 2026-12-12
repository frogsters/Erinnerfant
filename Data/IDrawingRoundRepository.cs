using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Stores the silent stroke records of "Malstunde" (issue #48).</summary>
public interface IDrawingRoundRepository
{
    /// <summary>Adds a round record.</summary>
    Task AddAsync(DrawingRoundRecord record);

    /// <summary>Gets the latest round records, newest first.</summary>
    Task<IReadOnlyList<DrawingRoundRecord>> GetRecentAsync(int count);
}
