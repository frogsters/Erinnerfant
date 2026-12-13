using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Diary;

/// <summary>
/// Pure rules for the diary messages of the gentle impulses (issue #53): how many days have passed since the last
/// personal diary entry and when that pause is worth naming. A diary entry is a note the user typed or spoke
/// (<see cref="IsPersonalNote"/>); appointments, calls and automatic entries do not count.
/// </summary>
public static class DiaryGapPolicy
{
    /// <summary>The number of days without a diary entry from which the pause is named, e.g. "seit 3 Tagen".</summary>
    public const int GapThresholdDays = 3;

    /// <summary>How many days back the entries are read to find the last one.</summary>
    public const int LookbackDays = 30;

    /// <summary>Gets the days since the last personal diary entry, 0 if there is one today, or <c>null</c> if the entries hold none.</summary>
    /// <param name="entries">The data pool entries of the last <see cref="LookbackDays"/> days.</param>
    /// <param name="today">The current local day; entries after it are ignored.</param>
    public static int? GetDaysWithoutEntry(IReadOnlyList<DataPoolEntry> entries, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var days = entries
            .Where(e => IsPersonalNote(e) && e.Day <= today)
            .Select(e => e.Day)
            .ToList();
        return days.Count == 0 ? null : today.DayNumber - days.Max().DayNumber;
    }

    /// <summary>
    /// Gets a value indicating whether <paramref name="entry"/> is a personal note: a logged event the user typed or
    /// spoke. Checked list entries, call notes and calendar imports are no personal notes.
    /// </summary>
    public static bool IsPersonalNote(DataPoolEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind == DataPoolSourceKind.Event && entry.EventSource is EventSource.Manual or EventSource.Voice;
    }

    /// <summary>Gets a value indicating whether the pause is long enough to be named with its number of days.</summary>
    /// <param name="daysWithoutEntry">The result of <see cref="GetDaysWithoutEntry"/>.</param>
    public static bool IsGap(int? daysWithoutEntry) => daysWithoutEntry is >= GapThresholdDays;

    /// <summary>
    /// Gets a value indicating whether a gentle recommendation to write a diary entry fits: there is none today, whether
    /// the last one is known or not.
    /// </summary>
    /// <param name="daysWithoutEntry">The result of <see cref="GetDaysWithoutEntry"/>.</param>
    public static bool NeedsGentleHint(int? daysWithoutEntry) => daysWithoutEntry is null or > 0;
}
