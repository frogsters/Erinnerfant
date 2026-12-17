using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// An alarm the senior set on the clock page (issue #106): a local wall-clock time that rings once or on chosen weekdays.
/// </summary>
public class Alarm
{
    /// <summary>Gets or sets the id.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the hour (0–23) in the device's local time.</summary>
    public int Hour { get; set; }

    /// <summary>Gets or sets the minute (0–59).</summary>
    public int Minute { get; set; }

    /// <summary>Gets or sets the weekdays the alarm repeats on; <see cref="AlarmWeekdays.None"/> rings once.</summary>
    public AlarmWeekdays Weekdays { get; set; }

    /// <summary>Gets or sets a value indicating whether the alarm is switched on.</summary>
    public bool IsEnabled { get; set; }

    /// <summary>Gets or sets a value indicating whether <see cref="NextTriggerAt"/> is a snooze rather than the set time.</summary>
    public bool IsSnoozed { get; set; }

    /// <summary>Gets or sets when the alarm rings next (UTC); <c>null</c> while it is off.</summary>
    public DateTime? NextTriggerAt { get; set; }

    /// <summary>
    /// Gets or sets the instant (UTC) after which the next ring is searched: when the alarm was set or switched on, or when it
    /// last rang. It keeps an alarm from ringing twice for the same time and lets a ring missed while the device was off
    /// still sound shortly after.
    /// </summary>
    public DateTime ScheduledFrom { get; set; }
}
