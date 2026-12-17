using Erinnerfant.Models;
using Erinnerfant.Services.Clock;

namespace Erinnerfant.Tests;

/// <summary>
/// Issue #106: the next ring of an alarm in local wall-clock time.
/// </summary>
public sealed class AlarmScheduleTests
{
    private static readonly TimeZoneInfo Vienna = QuizTestData.Vienna;

    [Fact]
    public void OneTime_LaterToday_RingsToday()
    {
        var next = AlarmSchedule.NextOccurrence(7, 30, AlarmWeekdays.None, Local(2026, 12, 17, 6, 0), Vienna);

        Assert.Equal(Local(2026, 12, 17, 7, 30), next);
    }

    [Fact]
    public void OneTime_AlreadyPassed_RingsTomorrow()
    {
        var next = AlarmSchedule.NextOccurrence(7, 30, AlarmWeekdays.None, Local(2026, 12, 17, 7, 30), Vienna);

        Assert.Equal(Local(2026, 12, 18, 7, 30), next);
    }

    [Fact]
    public void Workdays_OnFridayEvening_RingOnMonday()
    {
        // 18 Dec 2026 is a Friday.
        var next = AlarmSchedule.NextOccurrence(7, 0, AlarmWeekdays.Workdays, Local(2026, 12, 18, 20, 0), Vienna);

        Assert.Equal(Local(2026, 12, 21, 7, 0), next);
    }

    [Fact]
    public void WeeklyAlarm_PassedToday_RingsInAWeek()
    {
        // 17 Dec 2026 is a Thursday.
        var next = AlarmSchedule.NextOccurrence(7, 0, AlarmWeekdays.Thursday, Local(2026, 12, 17, 8, 0), Vienna);

        Assert.Equal(Local(2026, 12, 24, 7, 0), next);
    }

    [Fact]
    public void TimeSkippedBySpringForward_RingsRightAfterTheGap()
    {
        // On 28 Mar 2027 Vienna jumps from 02:00 to 03:00.
        var next = AlarmSchedule.NextOccurrence(2, 30, AlarmWeekdays.None, Local(2027, 3, 28, 1, 0), Vienna);

        Assert.Equal(new DateTimeOffset(2027, 3, 28, 1, 0, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void TimeRepeatedByFallBack_RingsAtTheFirstOccurrence()
    {
        // On 31 Oct 2027 Vienna goes back from 03:00 to 02:00; 02:30 occurs first at 00:30 UTC.
        var next = AlarmSchedule.NextOccurrence(2, 30, AlarmWeekdays.None, new DateTimeOffset(2027, 10, 30, 22, 0, 0, TimeSpan.Zero), Vienna);

        Assert.Equal(new DateTimeOffset(2027, 10, 31, 0, 30, 0, TimeSpan.Zero), next);
    }

    [Fact]
    public void SameInstant_InAnotherZone_FollowsTheLocalTime()
    {
        var newYork = TimeZoneInfo.FindSystemTimeZoneById("America/New_York");

        var next = AlarmSchedule.NextOccurrence(7, 0, AlarmWeekdays.None, Local(2026, 12, 17, 6, 0), newYork);

        Assert.Equal(new DateTimeOffset(2026, 12, 17, 12, 0, 0, TimeSpan.Zero), next);
    }

    [Theory]
    [InlineData(24, 0)]
    [InlineData(-1, 0)]
    [InlineData(7, 60)]
    public void InvalidTime_Throws(int hour, int minute) =>
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            AlarmSchedule.NextOccurrence(hour, minute, AlarmWeekdays.None, DateTimeOffset.UnixEpoch, Vienna));

    private static DateTimeOffset Local(int year, int month, int day, int hour, int minute)
    {
        var local = new DateTime(year, month, day, hour, minute, 0);
        return new DateTimeOffset(local, Vienna.GetUtcOffset(local));
    }
}
