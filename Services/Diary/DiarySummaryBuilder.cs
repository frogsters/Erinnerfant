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

        var highlights = SelectHighlights(GroupCallsByPerson(relevant).ToList(), MaxHighlights).Select(FormatHighlight).ToList();
        relevant = CountCallsOncePerPerson(relevant);
        var highlightText = JoinList(highlights);
        var text = relevant.Count <= highlights.Count
            ? string.Format(CultureInfo.InvariantCulture, AppResources.DiarySummaryHighlightsOnlyFormat, highlightText)
            : string.Format(CultureInfo.InvariantCulture, AppResources.DiarySummaryFormat, JoinList(FormatCounts(relevant)), highlightText);

        return new DiarySummary(day, Capitalize(LowercaseDuInsideSentence(text)), relevant.Count);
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
    /// Replaces the calls with one entry per person (issue #153), so the counts say e.g. "ein Anruf" when one person
    /// called three times. Other entries stay unchanged.
    /// </summary>
    private static List<DataPoolEntry> CountCallsOncePerPerson(List<DataPoolEntry> entries) =>
        entries
            .Where(e => e.Kind != DataPoolSourceKind.Call)
            .Concat(entries.Where(e => e.Kind == DataPoolSourceKind.Call).GroupBy(PersonKey).Select(g => g.First()))
            .ToList();

    private static string PersonKey(DataPoolEntry call) =>
        call.RelatedContactId is { } contactId
            ? contactId.ToString()
            : "name:" + call.Title.Trim().ToUpperInvariant();

    /// <inheritdoc />
    public IReadOnlyList<DataPoolEntry> SelectHighlights(IReadOnlyList<DataPoolEntry> entries, int maxCount)
    {
        ArgumentNullException.ThrowIfNull(entries);
        var ranked = entries
            .Where(e => e.Kind != DataPoolSourceKind.Contact)
            .GroupBy(GetCategory)
            .OrderBy(group => group.Key)
            .Select(group => RankWithinCategory(group.Key, group).ToList())
            .ToList();

        var picked = new List<DataPoolEntry>();
        for (var round = 0; picked.Count < maxCount && ranked.Any(list => list.Count > round); round++)
        {
            picked.AddRange(ranked.Where(list => list.Count > round).Select(list => list[round]).Take(maxCount - picked.Count));
        }

        return picked.OrderBy(e => e.LocalTime).ToList();
    }

    /// <summary>
    /// Merges the calls of each person into one entry (issue #153), placed at the person's latest call, whose title
    /// becomes the whole phrase shown in the summary, e.g. "Elisabeth hat angerufen".
    /// </summary>
    private static IEnumerable<DataPoolEntry> GroupCallsByPerson(IEnumerable<DataPoolEntry> entries)
    {
        var list = entries.ToList();
        var grouped = list
            .Where(e => e.Kind == DataPoolSourceKind.Call)
            .GroupBy(PersonKey)
            .Select(group =>
            {
                var calls = group.OrderBy(e => e.LocalTime).ToList();
                var latest = calls[^1];
                return latest with { Title = FormatCallGroup(calls), CallSummaryPhrase = true };
            });
        return list.Where(e => e.Kind != DataPoolSourceKind.Call).Concat(grouped);
    }

    /// <summary>Formats the calls of one person without a time, e.g. "Elisabeth hat 3× angerufen".</summary>
    internal static string FormatCallGroup(IReadOnlyList<DataPoolEntry> calls)
    {
        var name = Shorten(calls[0].Title);
        static CallOutcome Outcome(DataPoolEntry c) =>
            CallRules.GetOutcome(c.CallDirection ?? CallDirection.Unknown, Seconds(c), c.IsManualCall);

        var incoming = calls.Count(c => c.CallDirection is CallDirection.Incoming or CallDirection.Missed or CallDirection.Rejected);
        if (incoming > 1)
        {
            return string.Format(CultureInfo.InvariantCulture, AppResources.TodayCallsFromPersonManyFormat, name, incoming);
        }

        if (incoming == 1)
        {
            return string.Format(CultureInfo.InvariantCulture, AppResources.TodayCallFromPersonFormat, name);
        }

        if (calls.Any(c => c.CallDirection == CallDirection.Outgoing || Outcome(c) == CallOutcome.Manual))
        {
            var template = calls.All(c => Outcome(c) == CallOutcome.OutgoingUnanswered)
                ? AppResources.TodayCallToPersonUnansweredFormat
                : AppResources.TodayCallToPersonFormat;
            return string.Format(CultureInfo.InvariantCulture, template, name);
        }

        return string.Format(CultureInfo.InvariantCulture, AppResources.DiarySummaryCallOtherFormat, name);
    }

    // Without a known length an outgoing call counts as answered; only a stored length of zero means "not reached".
    private static int Seconds(DataPoolEntry call) =>
        call.Duration is { } d ? (int)d.TotalSeconds : call.CallDirection == CallDirection.Outgoing ? 1 : 0;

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
        var title = entry.CallSummaryPhrase ? entry.Title : Shorten(entry.Title);
        var template = GetCategory(entry) switch
        {
            SummaryCategory.Appointment => entry.HasTimeOfDay
                ? AppResources.DiarySummaryAppointmentAtFormat
                : AppResources.DiarySummaryAppointmentFormat,
            SummaryCategory.Call when entry.CallSummaryPhrase => "{0}",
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

    /// <summary>
    /// Writes "Du" in lower case when it stands inside the sentence, e.g. "Elisabeth hat angerufen und du hast Anna
    /// angerufen" (issue #153). The first word is capitalized afterwards.
    /// </summary>
    internal static string LowercaseDuInsideSentence(string text) =>
        System.Text.RegularExpressions.Regex.Replace(text, @"(?<!^)(?<![.!?]\s)\bDu\b", "du");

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
