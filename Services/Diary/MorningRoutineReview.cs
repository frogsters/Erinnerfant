using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Diary;

/// <summary>The calm morning review of issue #49: yesterday's summary and highlights and the highlights of the last week.</summary>
/// <param name="Today">The local day of the review.</param>
/// <param name="Yesterday">The summary sentence of yesterday.</param>
/// <param name="YesterdayHighlights">The most important entries of yesterday, chronologically.</param>
/// <param name="WeekHighlights">The most important entries of the six days before yesterday, chronologically.</param>
/// <param name="IsCompletedToday">Whether the morning routine was already completed today.</param>
/// <param name="IsIncomplete">Whether a diary source could not be read.</param>
public sealed record MorningRoutineReview(
    DateOnly Today,
    DiarySummary Yesterday,
    IReadOnlyList<DataPoolEntry> YesterdayHighlights,
    IReadOnlyList<DataPoolEntry> WeekHighlights,
    bool IsCompletedToday,
    bool IsIncomplete)
{
    /// <summary>Gets a value indicating whether neither yesterday nor the last week have entries.</summary>
    public bool IsEmpty => YesterdayHighlights.Count == 0 && WeekHighlights.Count == 0;
}
