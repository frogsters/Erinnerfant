using Erinnerfant.Models;

namespace Erinnerfant.Services.Clock;

/// <summary>
/// The alarms of the clock page (issue #106): the senior sets them, they ring once or on chosen weekdays and can be
/// snoozed. Every change schedules the next ring through <see cref="IAlarmScheduler"/>.
/// </summary>
public interface IAlarmService
{
    /// <summary>Raised after alarms were added, changed, rung or deleted; may be raised on any thread.</summary>
    event EventHandler? AlarmsChanged;

    /// <summary>Gets all alarms ordered by time of day.</summary>
    Task<IReadOnlyList<Alarm>> GetAlarmsAsync();

    /// <summary>Gets one alarm, or <c>null</c> if it does not exist.</summary>
    Task<Alarm?> GetAlarmAsync(Guid id);

    /// <summary>Adds an alarm, or changes the alarm <paramref name="id"/>, and switches it on.</summary>
    /// <param name="id">The alarm to change, or <c>null</c> for a new one.</param>
    /// <param name="hour">The hour, 0–23.</param>
    /// <param name="minute">The minute, 0–59.</param>
    /// <param name="weekdays">The repeat days; <see cref="AlarmWeekdays.None"/> rings once.</param>
    /// <returns>The saved alarm.</returns>
    /// <exception cref="ArgumentOutOfRangeException">The time is invalid.</exception>
    /// <exception cref="KeyNotFoundException">The alarm <paramref name="id"/> does not exist.</exception>
    Task<Alarm> SaveAsync(Guid? id, int hour, int minute, AlarmWeekdays weekdays);

    /// <summary>Switches an alarm on or off; switching off also ends a snooze.</summary>
    /// <exception cref="KeyNotFoundException">The alarm does not exist.</exception>
    Task SetEnabledAsync(Guid id, bool isEnabled);

    /// <summary>Deletes an alarm; an unknown id is ignored.</summary>
    Task DeleteAsync(Guid id);

    /// <summary>
    /// Recalculates every ring and schedules the next one, e.g. after a restart, an app update or a change of the system
    /// time or time zone.
    /// </summary>
    Task RescheduleAsync();

    /// <summary>
    /// Takes the alarms due now: a one-time alarm switches itself off, a repeating one moves on to its next day. Rings
    /// missed by more than <see cref="AlarmService.LateTolerance"/>, e.g. while the device was off, are skipped silently.
    /// </summary>
    /// <returns>The alarms that should ring now.</returns>
    Task<IReadOnlyList<Alarm>> RingDueAsync();

    /// <summary>Lets a ringing alarm ring again after <see cref="AlarmService.SnoozeDuration"/>.</summary>
    /// <exception cref="KeyNotFoundException">The alarm does not exist.</exception>
    Task SnoozeAsync(Guid id);

    /// <summary>Turns a ringing or snoozed alarm off; a snooze ends, the alarm itself stays as set.</summary>
    Task DismissAsync(Guid id);
}
