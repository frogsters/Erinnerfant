using Erinnerfant.Services.DataPool;

namespace Erinnerfant.Services.Diary;

/// <summary>
/// Rules of the diary filters: their order, their query values of the diary route and which entries they keep.
/// </summary>
public static class DiaryFilters
{
    /// <summary>Query parameter of <see cref="Routes.Diary"/> naming the filter to open, e.g. <c>?filter=calls</c>.</summary>
    public const string QueryKey = "filter";

    /// <summary>Gets every filter in the order of the chips.</summary>
    public static IReadOnlyList<DiaryFilter> Ordered { get; } =
        [DiaryFilter.All, DiaryFilter.Calls, DiaryFilter.Trips, DiaryFilter.Notes, DiaryFilter.Photos];

    /// <summary>Gets the query value of <paramref name="filter"/>, e.g. <c>calls</c>.</summary>
    public static string ToQueryValue(DiaryFilter filter) => filter switch
    {
        DiaryFilter.Calls => "calls",
        DiaryFilter.Trips => "trips",
        DiaryFilter.Notes => "notes",
        DiaryFilter.Photos => "photos",
        _ => "all"
    };

    /// <summary>Reads a query value written by <see cref="ToQueryValue"/>; case-insensitive.</summary>
    /// <param name="value">The query value.</param>
    /// <param name="filter">The filter, <see cref="DiaryFilter.All"/> if unknown.</param>
    /// <returns><c>true</c> if <paramref name="value"/> names a filter.</returns>
    public static bool TryParse(string? value, out DiaryFilter filter)
    {
        foreach (var candidate in Ordered)
        {
            if (string.Equals(ToQueryValue(candidate), value?.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                filter = candidate;
                return true;
            }
        }

        filter = DiaryFilter.All;
        return false;
    }

    /// <summary>Gets the absolute shell location of the diary tab opened with <paramref name="filter"/>.</summary>
    public static string CreateLocation(DiaryFilter filter) => $"//{Routes.Diary}?{QueryKey}={ToQueryValue(filter)}";

    /// <summary>Gets the kind of diary entry <paramref name="entry"/> is shown as.</summary>
    public static DiaryEntryKind GetKind(DataPoolEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Kind switch
        {
            DataPoolSourceKind.Call => DiaryEntryKind.Call,
            DataPoolSourceKind.Place when entry.IsVehicleTrip => DiaryEntryKind.Trip,
            DataPoolSourceKind.Event when entry.EventSource is Models.EventSource.Manual or Models.EventSource.Voice or Models.EventSource.CallLog => DiaryEntryKind.Note,
            _ => DiaryEntryKind.Other
        };
    }

    /// <summary>Gets a value indicating whether <paramref name="filter"/> shows entries of <paramref name="kind"/>.</summary>
    public static bool Shows(DiaryFilter filter, DiaryEntryKind kind) => filter switch
    {
        DiaryFilter.All => true,
        DiaryFilter.Calls => kind == DiaryEntryKind.Call,
        DiaryFilter.Trips => kind == DiaryEntryKind.Trip,
        DiaryFilter.Notes => kind == DiaryEntryKind.Note,
        DiaryFilter.Photos => kind == DiaryEntryKind.Photos,
        _ => false
    };
}
