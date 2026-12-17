using Erinnerfant.Models;

namespace Erinnerfant.Services.Clock;

/// <summary>
/// Finds when an alarm rings next (issue #106). Alarm times are local wall-clock times, so the result follows the time zone
/// and its daylight saving changes: a time skipped in spring rings at the first valid minute after it, a time that occurs
/// twice in autumn rings at its first occurrence.
/// </summary>
public static class AlarmSchedule
{
    /// <summary>
    /// Gets the first instant strictly after <paramref name="after"/> at which an alarm set to
    /// <paramref name="hour"/>:<paramref name="minute"/> on <paramref name="weekdays"/> rings in <paramref name="zone"/>.
    /// </summary>
    /// <param name="hour">The hour, 0–23.</param>
    /// <param name="minute">The minute, 0–59.</param>
    /// <param name="weekdays">The repeat days; <see cref="AlarmWeekdays.None"/> means any day.</param>
    /// <param name="after">The instant to search from.</param>
    /// <param name="zone">The time zone of the wall-clock time.</param>
    /// <returns>The next ring as UTC instant.</returns>
    public static DateTimeOffset NextOccurrence(int hour, int minute, AlarmWeekdays weekdays, DateTimeOffset after, TimeZoneInfo zone)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hour);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hour, 23);
        ArgumentOutOfRangeException.ThrowIfNegative(minute);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minute, 59);
        ArgumentNullException.ThrowIfNull(zone);

        var startDate = TimeZoneInfo.ConvertTime(after, zone).Date;

        // One extra day covers a time already passed today on a weekday that only repeats weekly.
        for (var day = 0; day <= 7; day++)
        {
            var date = startDate.AddDays(day);
            if (weekdays != AlarmWeekdays.None && !weekdays.Includes(date.DayOfWeek))
            {
                continue;
            }

            var candidate = ToInstant(DateTime.SpecifyKind(date.AddHours(hour).AddMinutes(minute), DateTimeKind.Unspecified), zone);
            if (candidate > after)
            {
                return candidate.ToUniversalTime();
            }
        }

        throw new InvalidOperationException("No occurrence within a week; the weekdays are invalid.");
    }

    private static DateTimeOffset ToInstant(DateTime local, TimeZoneInfo zone)
    {
        // A skipped time rings at the first valid minute after the gap.
        while (zone.IsInvalidTime(local))
        {
            local = local.AddMinutes(1);
        }

        var offset = zone.IsAmbiguousTime(local)
            ? zone.GetAmbiguousTimeOffsets(local).Max()
            : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset);
    }
}
