using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Selection, order and wording of the appointments widget (issue #100): all appointments of today plus the next few
/// ones, the remaining time in front of each title and a line already started today marked as past. Pure functions of
/// the appointments and the current time, so the widget can recompute them every minute without reading data again.
/// </summary>
public static class DashboardAppointmentPresentation
{
    /// <summary>The number of future appointments (after today) that follow the ones of today.</summary>
    public const int UpcomingCount = 3;

    /// <summary>The number of days ahead the widget looks for appointments.</summary>
    public const int LookaheadDays = 30;

    private const int DaysWithWeekday = 6;

    /// <summary>Gets the most lines the widget shows at <paramref name="textScale"/>; larger text leaves room for fewer.</summary>
    public static int MaxRows(TextScale textScale) => textScale switch
    {
        TextScale.ExtraSmall => 10,
        TextScale.Small => 8,
        TextScale.Normal => 7,
        TextScale.Large => 5,
        _ => 4
    };

    /// <summary>Gets a value indicating whether the timed <paramref name="appointment"/> has already started at <paramref name="now"/>.</summary>
    public static bool IsPast(Appointment appointment, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        return !appointment.IsAllDay && appointment.DateTime.Date == now.Date && appointment.DateTime <= now;
    }

    /// <summary>
    /// Chooses the lines of the widget: every appointment of today (all-day ones first, then by time) followed by the next
    /// <see cref="UpcomingCount"/> ones of later days. When there are more lines than <paramref name="maxRows"/>, the oldest
    /// past lines of today leave first.
    /// </summary>
    public static IReadOnlyList<DashboardAppointmentRow> BuildRows(IEnumerable<Appointment> appointments, DateTime now, int maxRows)
    {
        ArgumentNullException.ThrowIfNull(appointments);
        var ordered = appointments
            .Where(a => a.DateTime.Date >= now.Date)
            .OrderBy(a => a.DateTime.Date)
            .ThenBy(a => !a.IsAllDay)
            .ThenBy(a => a.DateTime)
            .ToList();
        var chosen = ordered.Where(a => a.DateTime.Date == now.Date)
            .Concat(ordered.Where(a => a.DateTime.Date > now.Date).Take(UpcomingCount))
            .ToList();

        while (chosen.Count > maxRows && IsPast(chosen[0], now))
        {
            chosen.RemoveAt(0);
        }

        return chosen.Take(maxRows).Select(a => ToRow(a, now)).ToList();
    }

    /// <summary>
    /// Gets the text on the left of a line: "ganztägig", "in 25 Min.", "in 3 Std." and the time itself once it has started
    /// today; "morgen 9:00" for tomorrow, "Mi 9:00" within the week and "24.12. 9:00" beyond.
    /// </summary>
    public static string FormatTime(Appointment appointment, DateTime now)
    {
        ArgumentNullException.ThrowIfNull(appointment);
        var day = appointment.DateTime.Date;
        var dayOffset = (day - now.Date).Days;
        var clock = appointment.DateTime.ToString("H:mm", CultureInfo.InvariantCulture);

        if (dayOffset <= 0)
        {
            return appointment.IsAllDay ? AppResources.AppointmentWidgetAllDay : FormatToday(appointment.DateTime, now, clock);
        }

        var dayText = dayOffset switch
        {
            1 => AppResources.AppointmentWidgetTomorrow,
            <= DaysWithWeekday => Weekday(day),
            _ => day.ToString("d.M.", CultureInfo.InvariantCulture)
        };
        var rest = appointment.IsAllDay ? AppResources.AppointmentWidgetAllDay : clock;
        return string.Format(CultureInfo.CurrentCulture, AppResources.AppointmentWidgetDayTimeFormat, dayText, rest);
    }

    private static string FormatToday(DateTime start, DateTime now, string clock)
    {
        var remaining = start - now;
        if (remaining <= TimeSpan.Zero)
        {
            return clock;
        }

        return remaining < TimeSpan.FromHours(1)
            ? string.Format(CultureInfo.CurrentCulture, AppResources.AppointmentWidgetInMinutesFormat, (int)Math.Ceiling(remaining.TotalMinutes))
            : string.Format(CultureInfo.CurrentCulture, AppResources.AppointmentWidgetInHoursFormat, (int)remaining.TotalHours);
    }

    private static string Weekday(DateTime day) => AppResources.AppointmentWidgetWeekdays.Split(';')[(int)day.DayOfWeek];

    private static DashboardAppointmentRow ToRow(Appointment appointment, DateTime now)
    {
        var time = FormatTime(appointment, now);
        var title = string.IsNullOrWhiteSpace(appointment.Title) ? AppResources.AppointmentWidgetUntitled : appointment.Title.Trim();
        var isPast = IsPast(appointment, now);
        var accessible = string.Format(
            CultureInfo.CurrentCulture,
            isPast ? AppResources.AppointmentWidgetPastFormat : AppResources.AppointmentWidgetRowFormat,
            time,
            title);
        return new DashboardAppointmentRow(appointment.Id, time, title, isPast, accessible);
    }
}
