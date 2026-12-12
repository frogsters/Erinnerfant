using Erinnerfant.Models;
using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Derives the <see cref="TodayCardState"/> from the data pool entries of one day. Pure and free of MAUI types.
/// </summary>
public static class TodayCardStateResolver
{
    /// <summary>Gets the state of <paramref name="day"/> from <paramref name="entries"/>; entries of other days and contact summaries are ignored.</summary>
    /// <param name="entries">The data pool entries, at least those of the day.</param>
    /// <param name="day">The local day the card is about, normally today.</param>
    public static TodayCardState Resolve(IReadOnlyList<DataPoolEntry> entries, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var relevant = entries.Where(e => e.Day == day && e.Kind != DataPoolSourceKind.Contact).ToList();
        if (relevant.Count == 0)
        {
            return TodayCardState.Empty;
        }

        return relevant.Any(IsPersonalNote) ? TodayCardState.HasNote : TodayCardState.NoNote;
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
}
