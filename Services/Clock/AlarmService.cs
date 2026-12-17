using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Clock;

/// <summary>
/// Default <see cref="IAlarmService"/>. Operations are serialized, because the alarm broadcast, the system events and the
/// clock page may change alarms at the same time.
/// </summary>
public sealed class AlarmService : IAlarmService, IDisposable
{
    /// <summary>How long "Schlummern" postpones a ringing alarm.</summary>
    public static readonly TimeSpan SnoozeDuration = TimeSpan.FromMinutes(5);

    /// <summary>How late a ring may still sound, e.g. right after the device was switched on again.</summary>
    public static readonly TimeSpan LateTolerance = TimeSpan.FromMinutes(30);

    // The system may deliver the wake-up a moment before the stored time.
    private static readonly TimeSpan EarlyTolerance = TimeSpan.FromSeconds(5);

    private readonly IAlarmRepository _repository;
    private readonly IAlarmScheduler _scheduler;
    private readonly TimeProvider _time;
    private readonly ILogger<AlarmService> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="AlarmService"/> class.
    /// </summary>
    public AlarmService(IAlarmRepository repository, IAlarmScheduler scheduler, TimeProvider time, ILogger<AlarmService> logger)
    {
        _repository = repository;
        _scheduler = scheduler;
        _time = time;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? AlarmsChanged;

    /// <inheritdoc />
    public async Task<IReadOnlyList<Alarm>> GetAlarmsAsync()
    {
        var alarms = await _repository.GetAllAsync().ConfigureAwait(false);
        return alarms.OrderBy(a => a.Hour).ThenBy(a => a.Minute).ThenBy(a => a.Weekdays).ToList();
    }

    /// <inheritdoc />
    public Task<Alarm?> GetAlarmAsync(Guid id) => _repository.GetAsync(id);

    /// <inheritdoc />
    public Task<Alarm> SaveAsync(Guid? id, int hour, int minute, AlarmWeekdays weekdays)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(hour);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hour, 23);
        ArgumentOutOfRangeException.ThrowIfNegative(minute);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(minute, 59);

        return ChangeAsync(alarms =>
        {
            var alarm = id is { } existing ? Find(alarms, existing) : AddNew(alarms);
            alarm.Hour = hour;
            alarm.Minute = minute;
            alarm.Weekdays = weekdays & AlarmWeekdays.Daily;
            Arm(alarm);
            return alarm;
        });
    }

    /// <inheritdoc />
    public Task SetEnabledAsync(Guid id, bool isEnabled) => ChangeAsync(alarms =>
    {
        var alarm = Find(alarms, id);
        if (isEnabled)
        {
            Arm(alarm);
        }
        else
        {
            alarm.IsEnabled = false;
            alarm.IsSnoozed = false;
        }

        return alarm;
    });

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _repository.DeleteAsync(id).ConfigureAwait(false);
            var alarms = await _repository.GetAllAsync().ConfigureAwait(false);
            ScheduleEarliest(alarms);
        }
        finally
        {
            _gate.Release();
        }

        AlarmsChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc />
    public Task RescheduleAsync() => ChangeAsync(_ => (Alarm?)null);

    /// <inheritdoc />
    public async Task<IReadOnlyList<Alarm>> RingDueAsync()
    {
        var ringing = new List<Alarm>();
        await ChangeAsync(alarms =>
        {
            var now = _time.GetUtcNow().UtcDateTime;
            foreach (var alarm in alarms.Where(a => a.IsEnabled && a.NextTriggerAt <= now + EarlyTolerance))
            {
                var dueAt = alarm.NextTriggerAt!.Value;
                if (now - dueAt <= LateTolerance)
                {
                    ringing.Add(alarm);
                }
                else
                {
                    _logger.LogInformation("Alarm {AlarmId} due at {DueAt:u} was missed and is skipped", alarm.Id, dueAt);
                }

                alarm.ScheduledFrom = dueAt > alarm.ScheduledFrom ? dueAt : alarm.ScheduledFrom;
                alarm.IsSnoozed = false;
                if (alarm.Weekdays == AlarmWeekdays.None)
                {
                    alarm.IsEnabled = false;
                }
            }

            return (Alarm?)null;
        }).ConfigureAwait(false);
        return ringing;
    }

    /// <inheritdoc />
    public Task SnoozeAsync(Guid id) => ChangeAsync(alarms =>
    {
        var alarm = Find(alarms, id);
        alarm.IsEnabled = true;
        alarm.IsSnoozed = true;
        alarm.NextTriggerAt = _time.GetUtcNow().UtcDateTime + SnoozeDuration;
        return alarm;
    });

    /// <inheritdoc />
    public Task DismissAsync(Guid id) => ChangeAsync(alarms =>
    {
        var alarm = alarms.FirstOrDefault(a => a.Id == id);
        if (alarm is { IsSnoozed: true })
        {
            alarm.IsSnoozed = false;
            if (alarm.Weekdays == AlarmWeekdays.None)
            {
                alarm.IsEnabled = false;
            }
        }

        return alarm;
    });

    /// <inheritdoc />
    public void Dispose() => _gate.Dispose();

    private static Alarm Find(List<Alarm> alarms, Guid id) =>
        alarms.FirstOrDefault(a => a.Id == id) ?? throw new KeyNotFoundException($"Alarm {id} not found.");

    private static Alarm AddNew(List<Alarm> alarms)
    {
        var alarm = new Alarm { Id = Guid.NewGuid() };
        alarms.Add(alarm);
        return alarm;
    }

    /// <summary>Switches an alarm on, counting from now, so a time already passed today rings next time.</summary>
    private void Arm(Alarm alarm)
    {
        alarm.IsEnabled = true;
        alarm.IsSnoozed = false;
        alarm.ScheduledFrom = _time.GetUtcNow().UtcDateTime;
    }

    /// <summary>
    /// Loads all alarms, applies <paramref name="change"/>, recalculates every ring, saves them and schedules the earliest.
    /// </summary>
    private async Task<T> ChangeAsync<T>(Func<List<Alarm>, T> change)
    {
        T result;
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var alarms = await _repository.GetAllAsync().ConfigureAwait(false);
            result = change(alarms);
            var now = _time.GetUtcNow();
            foreach (var alarm in alarms)
            {
                alarm.NextTriggerAt = NextTrigger(alarm, now);
            }

            await _repository.SaveAsync(alarms).ConfigureAwait(false);
            ScheduleEarliest(alarms);
        }
        finally
        {
            _gate.Release();
        }

        AlarmsChanged?.Invoke(this, EventArgs.Empty);
        return result;
    }

    private DateTime? NextTrigger(Alarm alarm, DateTimeOffset now)
    {
        if (!alarm.IsEnabled)
        {
            return null;
        }

        if (alarm.IsSnoozed && alarm.NextTriggerAt is { } snoozedUntil)
        {
            return snoozedUntil;
        }

        // A ring missed shortly before, e.g. while the device restarted, still sounds; one already rung never again.
        var scheduledFrom = new DateTimeOffset(DateTime.SpecifyKind(alarm.ScheduledFrom, DateTimeKind.Utc));
        var lateLimit = now - LateTolerance;
        var after = scheduledFrom > lateLimit ? scheduledFrom : lateLimit;
        return AlarmSchedule.NextOccurrence(alarm.Hour, alarm.Minute, alarm.Weekdays, after, _time.LocalTimeZone).UtcDateTime;
    }

    private void ScheduleEarliest(IEnumerable<Alarm> alarms)
    {
        var next = alarms.Where(a => a.IsEnabled && a.NextTriggerAt is not null).Min(a => a.NextTriggerAt);
        if (next is { } triggerAt)
        {
            _scheduler.Schedule(new DateTimeOffset(DateTime.SpecifyKind(triggerAt, DateTimeKind.Utc)));
            _logger.LogInformation("Next alarm scheduled for {TriggerAt:u}", triggerAt);
        }
        else
        {
            _scheduler.Cancel();
        }
    }
}
