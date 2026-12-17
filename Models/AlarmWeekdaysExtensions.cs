namespace Erinnerfant.Models;

/// <summary>
/// Conversions between <see cref="AlarmWeekdays"/> and <see cref="DayOfWeek"/>.
/// </summary>
public static class AlarmWeekdaysExtensions
{
    /// <summary>The weekdays in German order, Monday first.</summary>
    public static readonly IReadOnlyList<DayOfWeek> WeekOrder =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday,
        DayOfWeek.Sunday
    ];

    /// <summary>Gets the flag of <paramref name="day"/>.</summary>
    public static AlarmWeekdays ToAlarmWeekday(this DayOfWeek day) => day switch
    {
        DayOfWeek.Monday => AlarmWeekdays.Monday,
        DayOfWeek.Tuesday => AlarmWeekdays.Tuesday,
        DayOfWeek.Wednesday => AlarmWeekdays.Wednesday,
        DayOfWeek.Thursday => AlarmWeekdays.Thursday,
        DayOfWeek.Friday => AlarmWeekdays.Friday,
        DayOfWeek.Saturday => AlarmWeekdays.Saturday,
        DayOfWeek.Sunday => AlarmWeekdays.Sunday,
        _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Unknown weekday.")
    };

    /// <summary>Gets a value indicating whether <paramref name="weekdays"/> contains <paramref name="day"/>.</summary>
    public static bool Includes(this AlarmWeekdays weekdays, DayOfWeek day) => (weekdays & day.ToAlarmWeekday()) != 0;
}
