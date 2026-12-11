using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Diary;

/// <summary>
/// Default <see cref="IDiarySummaryBuilder"/>: counts appointments, logged entries, calls, place visits and trips,
/// picks the most important entries (one per type first, in the order of these types) and joins both with the
/// sentence templates of the app resources, e.g. "Ein Termin und 2 Anrufe, darunter Termin „Arzt“ um 10:00 Uhr
/// und Anruf von Anna."
/// </summary>
public sealed class DiarySummaryBuilder : IDiarySummaryBuilder
{
    /// <summary>Maximum number of entries named in the sentence.</summary>
    public const int MaxHighlights = 3;

    /// <summary>Titles longer than this are shortened at a word boundary, so the sentence stays readable.</summary>
    public const int MaxTitleLength = 40;

    /// <inheritdoc />
    public DiarySummary Build(DateOnly day, DateOnly today, IReadOnlyList<DataPoolEntry> entries)
    {
        ArgumentNullException.ThrowIfNull(entries);

        var relevant = entries
            .Where(e => e.Day == day && e.Kind != DataPoolSourceKind.Contact)
            .OrderBy(e => e.LocalTime)
            .ToList();
        if (relevant.Count == 0)
        {
            return new DiarySummary(day, day >= today ? AppResources.DiarySummaryEmptyToday : AppResources.DiarySummaryEmptyDay, 0);
        }

        var highlights = PickHighlights(relevant).Select(FormatHighlight).ToList();
        var highlightText = JoinList(highlights);
        var text = relevant.Count <= highlights.Count
            ? string.Format(CultureInfo.InvariantCulture, AppResources.DiarySummaryHighlightsOnlyFormat, highlightText)
            : string.Format(CultureInfo.InvariantCulture, AppResources.DiarySummaryFormat, JoinList(FormatCounts(relevant)), highlightText);

        return new DiarySummary(day, Capitalize(text), relevant.Count);
    }

    /// <summary>Gets the type of an entry; the order of the values is their importance.</summary>
    internal static SummaryCategory GetCategory(DataPoolEntry entry) => entry.Kind switch
    {
        DataPoolSourceKind.Appointment => SummaryCategory.Appointment,
        DataPoolSourceKind.Call => SummaryCategory.Call,
        DataPoolSourceKind.Place => entry.IsVehicleTrip ? SummaryCategory.Trip : SummaryCategory.Visit,
        _ => SummaryCategory.Event
    };

    /// <summary>
    /// Picks up to <see cref="MaxHighlights"/> entries: the most important one of every type first, then further
    /// entries of the most important types, finally in chronological order.
    /// </summary>
    private static IEnumerable<DataPoolEntry> PickHighlights(IReadOnlyList<DataPoolEntry> entries)
    {
        var ranked = entries
            .GroupBy(GetCategory)
            .OrderBy(group => group.Key)
            .Select(group => RankWithinCategory(group.Key, group).ToList())
            .ToList();

        var picked = new List<DataPoolEntry>();
        for (var round = 0; picked.Count < MaxHighlights && ranked.Any(list => list.Count > round); round++)
        {
            picked.AddRange(ranked.Where(list => list.Count > round).Select(list => list[round]).Take(MaxHighlights - picked.Count));
        }

        return picked.OrderBy(e => e.LocalTime);
    }

    private static IEnumerable<DataPoolEntry> RankWithinCategory(SummaryCategory category, IEnumerable<DataPoolEntry> entries) => category switch
    {
        // The longest stay tells most about the day.
        SummaryCategory.Visit => entries.OrderByDescending(e => e.Duration ?? TimeSpan.Zero).ThenBy(e => e.LocalTime),

        // Calls that took place matter more than missed ones.
        SummaryCategory.Call => entries.OrderBy(e => e.CallDirection == CallDirection.Missed).ThenBy(e => e.LocalTime),
        _ => entries.OrderBy(e => e.LocalTime)
    };

    private static IEnumerable<string> FormatCounts(IReadOnlyList<DataPoolEntry> entries) =>
        entries
            .GroupBy(GetCategory)
            .OrderBy(group => group.Key)
            .Select(group => FormatCount(group.Key, group.Count()));

    private static string FormatCount(SummaryCategory category, int count)
    {
        var (one, many) = category switch
        {
            SummaryCategory.Appointment => (AppResources.DiarySummaryAppointmentsOne, AppResources.DiarySummaryAppointmentsFormat),
            SummaryCategory.Call => (AppResources.DiarySummaryCallsOne, AppResources.DiarySummaryCallsFormat),
            SummaryCategory.Visit => (AppResources.DiarySummaryVisitsOne, AppResources.DiarySummaryVisitsFormat),
            SummaryCategory.Trip => (AppResources.DiarySummaryTripsOne, AppResources.DiarySummaryTripsFormat),
            _ => (AppResources.DiarySummaryEventsOne, AppResources.DiarySummaryEventsFormat)
        };

        return count == 1 ? one : string.Format(CultureInfo.InvariantCulture, many, count);
    }

    private static string FormatHighlight(DataPoolEntry entry)
    {
        var title = Shorten(entry.Title);
        var template = GetCategory(entry) switch
        {
            SummaryCategory.Appointment => entry.HasTimeOfDay
                ? AppResources.DiarySummaryAppointmentAtFormat
                : AppResources.DiarySummaryAppointmentFormat,
            SummaryCategory.Call => entry.CallDirection switch
            {
                CallDirection.Incoming => AppResources.DiarySummaryCallIncomingFormat,
                CallDirection.Outgoing => AppResources.DiarySummaryCallOutgoingFormat,
                CallDirection.Missed => AppResources.DiarySummaryCallMissedFormat,
                _ => AppResources.DiarySummaryCallOtherFormat
            },
            SummaryCategory.Visit => AppResources.DiarySummaryVisitFormat,
            SummaryCategory.Trip => AppResources.DiarySummaryTripFormat,
            _ => AppResources.DiarySummaryEventFormat
        };

        return string.Format(CultureInfo.InvariantCulture, template, title, entry.LocalTime);
    }

    /// <summary>Joins parts as "a", "a und b" or "a, b und c".</summary>
    private static string JoinList(IEnumerable<string> parts)
    {
        var list = parts.ToList();
        return list.Count <= 1
            ? string.Concat(list)
            : string.Join(AppResources.DiarySummaryListSeparator, list.Take(list.Count - 1)) + AppResources.DiarySummaryListLastSeparator + list[^1];
    }

    /// <summary>Shortens a long title at the last word boundary before <see cref="MaxTitleLength"/>.</summary>
    internal static string Shorten(string title)
    {
        var trimmed = title.Trim();
        if (trimmed.Length <= MaxTitleLength)
        {
            return trimmed;
        }

        var cut = trimmed.LastIndexOf(' ', MaxTitleLength - 1);
        return string.Concat(trimmed.AsSpan(0, cut > 0 ? cut : MaxTitleLength - 1).TrimEnd(), "…");
    }

    private static string Capitalize(string text) =>
        text.Length == 0 ? text : string.Concat(char.ToUpperInvariant(text[0]).ToString(), text.AsSpan(1));

    /// <summary>The entry types of the summary, ordered by importance.</summary>
    internal enum SummaryCategory
    {
        Appointment,
        Event,
        Call,
        Visit,
        Trip
    }
}
