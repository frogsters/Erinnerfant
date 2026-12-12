using Erinnerfant.Models;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Tests;

/// <summary>Quiet hours and the global budget of the periodic worker (issue #22).</summary>
public class ProactiveScheduleTests
{
    private static readonly ProactiveWorkerOptions Options = new();
    private static readonly DateTime DayStart = new(2026, 12, 10, 23, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Now = new(2026, 12, 11, 13, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Defaults_FollowTheConcept()
    {
        Assert.InRange(Options.Interval, TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(60));
        Assert.Equal(new TimeOnly(21, 0), QuietHours.Standard.Start);
        Assert.Equal(new TimeOnly(8, 0), QuietHours.Standard.End);
        Assert.Equal(1, Options.MaxPerHour);
        Assert.InRange(Options.MaxPerDay, AppSettings.MaxCheckInsPerDay, 10);
    }

    [Theory]
    [InlineData(21, 0, true)]
    [InlineData(23, 30, true)]
    [InlineData(0, 0, true)]
    [InlineData(7, 59, true)]
    [InlineData(8, 0, false)]
    [InlineData(12, 0, false)]
    [InlineData(20, 59, false)]
    public void QuietHours_RunFromNineInTheEveningToEightInTheMorning(int hour, int minute, bool expected)
    {
        Assert.Equal(expected, ProactiveSchedule.IsQuietTime(new TimeOnly(hour, minute), QuietHours.Standard));
    }

    [Fact]
    public void QuietHours_WithinOneDay_AreSupportedToo()
    {
        var lunch = new QuietHours(new TimeOnly(12, 0), new TimeOnly(14, 0));

        Assert.True(ProactiveSchedule.IsQuietTime(new TimeOnly(13, 0), lunch));
        Assert.False(ProactiveSchedule.IsQuietTime(new TimeOnly(14, 0), lunch));
        Assert.False(ProactiveSchedule.IsQuietTime(new TimeOnly(22, 0), lunch));
    }

    [Fact]
    public void Budget_WithoutDeliveries_IsOne()
    {
        Assert.Equal(1, ProactiveSchedule.GetRemainingBudget(Now, DayStart, [], Options));
    }

    [Fact]
    public void Budget_AllowsOnlyOneHintPerHour()
    {
        Assert.Equal(0, ProactiveSchedule.GetRemainingBudget(Now, DayStart, [Now.AddMinutes(-59)], Options));
        Assert.Equal(1, ProactiveSchedule.GetRemainingBudget(Now, DayStart, [Now.AddMinutes(-60)], Options));
    }

    [Fact]
    public void Budget_AllowsAtMostTheDailyMaximumOfHints()
    {
        var all = Enumerable.Range(1, Options.MaxPerDay).Select(h => Now.AddMinutes(-h * 70)).ToList();
        var oneLess = all.Skip(1).ToList();

        Assert.Equal(0, ProactiveSchedule.GetRemainingBudget(Now, DayStart, all, Options));
        Assert.Equal(1, ProactiveSchedule.GetRemainingBudget(Now, DayStart, oneLess, Options));
    }

    [Fact]
    public void Budget_CountsOnlyTheCurrentLocalDay()
    {
        var yesterday = Enumerable.Range(1, 4).Select(h => DayStart.AddHours(-h)).ToList();

        Assert.Equal(1, ProactiveSchedule.GetRemainingBudget(Now, DayStart, yesterday, Options));
    }
}
