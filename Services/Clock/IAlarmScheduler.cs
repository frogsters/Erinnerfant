namespace Erinnerfant.Services.Clock;

/// <summary>
/// Platform part of the alarms (issue #106): wakes the device for the next ring, even with a locked screen.
/// Only the earliest ring of all alarms is scheduled; <see cref="IAlarmService.RingDueAsync"/> then finds which alarms are due.
/// </summary>
public interface IAlarmScheduler
{
    /// <summary>Schedules the next ring, replacing an earlier one; a time in the past rings at once.</summary>
    /// <param name="triggerAt">The instant to ring at.</param>
    void Schedule(DateTimeOffset triggerAt);

    /// <summary>Cancels the scheduled ring, if any.</summary>
    void Cancel();
}
