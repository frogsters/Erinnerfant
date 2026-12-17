using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Texts of the start page clock, the clock page and the alarms (issues #106, #108).
/// </summary>
public static class ClockPresentation
{
    /// <summary>Formats a time of day, e.g. "07:05".</summary>
    public static string FormatTime(DateTimeOffset time) => time.ToString("HH:mm", CultureInfo.CurrentCulture);

    /// <summary>Formats an alarm time, e.g. "07:05".</summary>
    public static string FormatTime(int hour, int minute) =>
        new TimeOnly(hour, minute).ToString("HH:mm", CultureInfo.CurrentCulture);

    /// <summary>Formats the date of the start page and the clock page, e.g. "Donnerstag, 17. Dezember".</summary>
    public static string FormatDate(DateTimeOffset time) => time.ToString(AppResources.DashboardDateFormat, CultureInfo.CurrentCulture);

    /// <summary>Gets the short German name of a weekday, e.g. "Mo".</summary>
    public static string GetShortName(DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => AppResources.WeekdayShortMonday,
        DayOfWeek.Tuesday => AppResources.WeekdayShortTuesday,
        DayOfWeek.Wednesday => AppResources.WeekdayShortWednesday,
        DayOfWeek.Thursday => AppResources.WeekdayShortThursday,
        DayOfWeek.Friday => AppResources.WeekdayShortFriday,
        DayOfWeek.Saturday => AppResources.WeekdayShortSaturday,
        DayOfWeek.Sunday => AppResources.WeekdayShortSunday,
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Unknown weekday.")
    };

    /// <summary>Describes when an alarm repeats, e.g. "Einmal", "Täglich" or "Mo, Mi, Fr".</summary>
    public static string FormatRepeat(AlarmWeekdays weekdays) => (weekdays & AlarmWeekdays.Daily) switch
    {
        AlarmWeekdays.None => AppResources.AlarmRepeatOnce,
        AlarmWeekdays.Daily => AppResources.AlarmRepeatDaily,
        AlarmWeekdays.Workdays => AppResources.AlarmRepeatWorkdays,
        AlarmWeekdays.Saturday | AlarmWeekdays.Sunday => AppResources.AlarmRepeatWeekend,
        var days => string.Join(", ", AlarmWeekdaysExtensions.WeekOrder.Where(day => days.Includes(day)).Select(GetShortName))
    };
}
