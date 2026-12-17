using Erinnerfant.Models;
using Erinnerfant.Services.Clock;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #106: alarms are saved, rung once or repeatedly, snoozed, and always schedule their earliest ring.
/// </summary>
public sealed class AlarmServiceTests : IAsyncDisposable
{
    private static readonly TimeZoneInfo Vienna = QuizTestData.Vienna;

    private readonly TestDatabase _db = new();
    private readonly FakeAlarmScheduler _scheduler = new();
    private readonly FixedTimeProvider _time;
    private readonly AlarmService _service;

    public AlarmServiceTests()
    {
        // Thursday, 17 Dec 2026, 06:00 in Vienna.
        _time = new FixedTimeProvider(Local(17, 6, 0), Vienna);
        _service = new AlarmService(_db.Alarms, _scheduler, _time, NullLogger<AlarmService>.Instance);
    }

    public async ValueTask DisposeAsync()
    {
        _service.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task Save_NewAlarm_IsOn_AndSchedulesItsTime()
    {
        var changed = 0;
        _service.AlarmsChanged += (_, _) => changed++;

        var alarm = await _service.SaveAsync(null, 7, 30, AlarmWeekdays.None);

        var stored = Assert.Single(await _service.GetAlarmsAsync());
        Assert.Equal(alarm.Id, stored.Id);
        Assert.True(stored.IsEnabled);
        Assert.Equal(Local(17, 7, 30), _scheduler.ScheduledAt);
        Assert.Equal(1, changed);
    }

    [Fact]
    public async Task Save_TimeAlreadyPassed_RingsTomorrow()
    {
        await _service.SaveAsync(null, 5, 0, AlarmWeekdays.None);

        Assert.Equal(Local(18, 5, 0), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task Alarms_AreOrderedByTime_AndTheEarliestIsScheduled()
    {
        await _service.SaveAsync(null, 9, 0, AlarmWeekdays.None);
        await _service.SaveAsync(null, 6, 30, AlarmWeekdays.None);

        Assert.Equal(new[] { 6, 9 }, (await _service.GetAlarmsAsync()).Select(a => a.Hour));
        Assert.Equal(Local(17, 6, 30), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task SwitchingOff_TheOnlyAlarm_CancelsTheRing()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);

        await _service.SetEnabledAsync(alarm.Id, false);

        Assert.Null(_scheduler.ScheduledAt);
        Assert.Null((await _service.GetAlarmAsync(alarm.Id))!.NextTriggerAt);
    }

    [Fact]
    public async Task Delete_RemovesTheAlarm_AndCancelsItsRing()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);

        await _service.DeleteAsync(alarm.Id);

        Assert.Empty(await _service.GetAlarmsAsync());
        Assert.Null(_scheduler.ScheduledAt);
    }

    [Fact]
    public async Task RingDue_OneTimeAlarm_RingsOnce_AndSwitchesOff()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        _time.Now = Local(17, 7, 0);

        var ringing = await _service.RingDueAsync();
        var again = await _service.RingDueAsync();

        Assert.Equal(alarm.Id, Assert.Single(ringing).Id);
        Assert.Empty(again);
        Assert.False((await _service.GetAlarmAsync(alarm.Id))!.IsEnabled);
        Assert.Null(_scheduler.ScheduledAt);
    }

    [Fact]
    public async Task RingDue_RepeatingAlarm_MovesOnToItsNextDay()
    {
        await _service.SaveAsync(null, 7, 0, AlarmWeekdays.Workdays);
        _time.Now = Local(17, 7, 0, 3);

        Assert.Single(await _service.RingDueAsync());
        Assert.Equal(Local(18, 7, 0), _scheduler.ScheduledAt);

        _time.Now = Local(18, 7, 0, 3);
        Assert.Single(await _service.RingDueAsync());

        // Friday rang; the next ring is Monday.
        Assert.Equal(Local(21, 7, 0), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task RingDue_BeforeTheTime_RingsNothing()
    {
        await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        _time.Now = Local(17, 6, 59);

        Assert.Empty(await _service.RingDueAsync());
        Assert.Equal(Local(17, 7, 0), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task RingDue_MissedLongAgo_IsSkippedSilently()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.Daily);
        _time.Now = Local(17, 9, 0);

        Assert.Empty(await _service.RingDueAsync());
        Assert.Equal(Local(18, 7, 0).UtcDateTime, (await _service.GetAlarmAsync(alarm.Id))!.NextTriggerAt);
    }

    [Fact]
    public async Task Reschedule_ShortlyAfterAMissedRing_StillRingsIt()
    {
        // The device was off at 07:00 and is on again at 07:10.
        await _service.SaveAsync(null, 7, 0, AlarmWeekdays.Daily);
        _time.Now = Local(17, 7, 10);

        await _service.RescheduleAsync();
        var ringing = await _service.RingDueAsync();

        Assert.Single(ringing);
        Assert.Equal(Local(18, 7, 0), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task Reschedule_AfterTheRing_NeverRingsTheSameTimeAgain()
    {
        await _service.SaveAsync(null, 7, 0, AlarmWeekdays.Daily);
        _time.Now = Local(17, 7, 0);
        await _service.RingDueAsync();
        _time.Now = Local(17, 7, 2);

        await _service.RescheduleAsync();

        Assert.Empty(await _service.RingDueAsync());
        Assert.Equal(Local(18, 7, 0), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task Reschedule_AfterATimeZoneChange_FollowsTheLocalTime()
    {
        await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        _time.Zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/London");

        await _service.RescheduleAsync();

        Assert.Equal(new DateTimeOffset(2026, 12, 17, 7, 0, 0, TimeSpan.Zero), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task Snooze_RingsAgainAfterFiveMinutes_AndOneTimeAlarmStaysOnUntilThen()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        _time.Now = Local(17, 7, 0);
        await _service.RingDueAsync();

        await _service.SnoozeAsync(alarm.Id);

        var snoozed = (await _service.GetAlarmAsync(alarm.Id))!;
        Assert.True(snoozed.IsEnabled);
        Assert.True(snoozed.IsSnoozed);
        Assert.Equal(Local(17, 7, 5), _scheduler.ScheduledAt);

        _time.Now = Local(17, 7, 5);
        Assert.Single(await _service.RingDueAsync());
        Assert.False((await _service.GetAlarmAsync(alarm.Id))!.IsEnabled);
    }

    [Fact]
    public async Task Dismiss_DuringASnooze_EndsIt_AndKeepsTheRepeatingAlarm()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.Daily);
        _time.Now = Local(17, 7, 0);
        await _service.RingDueAsync();
        await _service.SnoozeAsync(alarm.Id);

        await _service.DismissAsync(alarm.Id);

        var stored = (await _service.GetAlarmAsync(alarm.Id))!;
        Assert.False(stored.IsSnoozed);
        Assert.True(stored.IsEnabled);
        Assert.Equal(Local(18, 7, 0), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task Save_ExistingAlarm_ChangesIt_AndSwitchesItOn()
    {
        var alarm = await _service.SaveAsync(null, 7, 0, AlarmWeekdays.None);
        await _service.SetEnabledAsync(alarm.Id, false);

        await _service.SaveAsync(alarm.Id, 8, 15, AlarmWeekdays.Saturday | AlarmWeekdays.Sunday);

        var stored = Assert.Single(await _service.GetAlarmsAsync());
        Assert.Equal((8, 15, AlarmWeekdays.Saturday | AlarmWeekdays.Sunday, true), (stored.Hour, stored.Minute, stored.Weekdays, stored.IsEnabled));
        Assert.Equal(Local(19, 8, 15), _scheduler.ScheduledAt);
    }

    [Fact]
    public async Task UnknownAlarm_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SaveAsync(Guid.NewGuid(), 7, 0, AlarmWeekdays.None));
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SnoozeAsync(Guid.NewGuid()));
    }

    private static DateTimeOffset Local(int day, int hour, int minute, int second = 0)
    {
        var local = new DateTime(2026, 12, day, hour, minute, second);
        return new DateTimeOffset(local, Vienna.GetUtcOffset(local)).ToUniversalTime();
    }

    private sealed class FakeAlarmScheduler : IAlarmScheduler
    {
        public DateTimeOffset? ScheduledAt { get; private set; }

        public void Schedule(DateTimeOffset triggerAt) => ScheduledAt = triggerAt.ToUniversalTime();

        public void Cancel() => ScheduledAt = null;
    }
}
