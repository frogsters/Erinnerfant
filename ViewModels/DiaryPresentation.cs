using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Localized texts and icons of the diary timeline.
/// </summary>
public static class DiaryPresentation
{
    /// <summary>Gets the day headline relative to today: "Heute", "Gestern", "Vorgestern" or "Vor 5 Tagen".</summary>
    /// <param name="day">The shown day.</param>
    /// <param name="today">The current local day.</param>
    public static string GetDayHeadline(DateOnly day, DateOnly today) => (today.DayNumber - day.DayNumber) switch
    {
        <= 0 => AppResources.DiaryToday,
        1 => AppResources.DiaryYesterday,
        2 => AppResources.DiaryDayBeforeYesterday,
        var days => string.Format(AppResources.DiaryDaysAgoFormat, days)
    };

    /// <summary>Gets the full date line below the headline, e.g. "Freitag, 11. Dezember 2026".</summary>
    public static string GetDateText(DateOnly day) => day.ToDateTime(TimeOnly.MinValue).ToString(AppResources.MainDateFormat);

    /// <summary>Gets the title of a photo tile, e.g. "Vormittag · Freitag, 11. Dezember".</summary>
    /// <param name="day">The day of the photos.</param>
    /// <param name="part">The part of the day, or <c>null</c> for the whole day.</param>
    public static string GetPhotoTileTitle(DateOnly day, DiaryDayPart? part)
    {
        var date = day.ToDateTime(TimeOnly.MinValue);
        return part switch
        {
            DiaryDayPart.Morning => string.Format(AppResources.DiaryPhotoTilePartFormat, AppResources.DiaryPhotoTileMorning, date),
            DiaryDayPart.Afternoon => string.Format(AppResources.DiaryPhotoTilePartFormat, AppResources.DiaryPhotoTileAfternoon, date),
            DiaryDayPart.Evening => string.Format(AppResources.DiaryPhotoTilePartFormat, AppResources.DiaryPhotoTileEvening, date),
            _ => string.Format(AppResources.DiaryPhotoTileDayFormat, date)
        };
    }

    /// <summary>Creates the timeline line of a data pool entry.</summary>
    public static DiaryEntryViewModel CreateEntry(DataPoolEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);

        var (text, detail) = GetTexts(entry);
        var timeText = entry.HasTimeOfDay ? string.Format(AppResources.DiaryTimeFormat, entry.LocalTime) : string.Empty;
        var spokenTime = entry.HasTimeOfDay ? string.Format(AppResources.DiaryTimeSpokenFormat, entry.LocalTime) : null;
        var accessible = string.Join(", ", new[] { spokenTime, text, detail }.Where(part => !string.IsNullOrEmpty(part)));

        return new DiaryEntryViewModel(DiaryFilters.GetKind(entry), timeText, GetGlyph(entry), text, detail ?? string.Empty, accessible);
    }

    private static (string Text, string? Detail) GetTexts(DataPoolEntry entry) => entry.Kind switch
    {
        DataPoolSourceKind.Place => (
            entry.IsVehicleTrip ? string.Format(AppResources.DiaryVehicleTripFormat, entry.Title) : entry.Title,
            entry.Duration is { } stay ? string.Format(AppResources.DiaryUntilFormat, entry.LocalTime + stay) : null),
        DataPoolSourceKind.Call => (
            entry.Detail ?? FormatCall(entry.CallDirection, entry.Title),
            entry.Duration is { } talk ? CallDurationFormatter.Format((int)talk.TotalSeconds) : null),
        _ => (entry.Title, entry.Detail)
    };

    private static string FormatCall(CallDirection? direction, string caller) => string.Format(
        direction switch
        {
            CallDirection.Incoming => AppResources.DiaryCallIncomingFormat,
            CallDirection.Outgoing => AppResources.DiaryCallOutgoingFormat,
            CallDirection.Missed or CallDirection.Rejected => AppResources.DiaryCallMissedFormat,
            _ => AppResources.DiaryCallOtherFormat
        },
        caller);

    private static string GetGlyph(DataPoolEntry entry) => entry.Kind switch
    {
        DataPoolSourceKind.Appointment => Icons.Appointments,
        DataPoolSourceKind.Place => entry.IsVehicleTrip ? Icons.Car : PlacePresentation.GetGlyph(entry.PlaceIcon ?? PlaceIcon.None),
        DataPoolSourceKind.Call => CallPresentation.GetGlyph(entry.CallDirection ?? CallDirection.Unknown),
        DataPoolSourceKind.Contact => Icons.Person,
        _ => entry.EventSource switch
        {
            EventSource.List => Icons.Lists,
            EventSource.CallLog => Icons.Call,
            EventSource.Calendar => Icons.Appointments,
            _ => Icons.LogEvent
        }
    };
}
