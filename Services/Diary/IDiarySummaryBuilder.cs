using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Diary;

/// <summary>
/// Summarizes the entries of one diary day in one clear sentence, strictly rule-based with text templates and
/// without any AI model: it counts the entry types and names the two or three most important entries.
/// </summary>
public interface IDiarySummaryBuilder
{
    /// <summary>Builds the summary of <paramref name="day"/>.</summary>
    /// <param name="day">The summarized local day.</param>
    /// <param name="today">The current local day; a day without entries gets a message of its own on today.</param>
    /// <param name="entries">The data pool entries of the day; contact summaries and entries of other days are ignored.</param>
    DiarySummary Build(DateOnly day, DateOnly today, IReadOnlyList<DataPoolEntry> entries);
}
