using Erinnerfant.Models;
using Erinnerfant.Services.Recall;

namespace Erinnerfant.Tests;

public class RecallSchedulerTests
{
    private static readonly DateTime Day = new(2026, 12, 7);

    private readonly RecallScheduler _scheduler = new();

    [Fact]
    public void CreateInitialTask_SchedulesNextDayAtStageZero()
    {
        var evt = new Event { Id = Guid.NewGuid(), Date = Day.AddHours(15) };

        var task = _scheduler.CreateInitialTask(evt);

        Assert.Equal(evt.Id, task.EventId);
        Assert.Equal(0, task.Stage);
        Assert.Equal(Day.AddDays(1), task.ScheduledFor);
        Assert.Null(task.Result);
    }

    [Theory]
    [InlineData(0, 1, 3)]
    [InlineData(1, 2, 7)]
    [InlineData(2, 3, 14)]
    [InlineData(4, 5, 60)]
    public void Correct_AdvancesToNextInterval(int stage, int expectedStage, int expectedDays)
    {
        var followUp = _scheduler.CreateFollowUpTask(Answered(stage, RecallResult.Correct), Day);

        Assert.NotNull(followUp);
        Assert.Equal(expectedStage, followUp!.Stage);
        Assert.Equal(Day.AddDays(expectedDays), followUp.ScheduledFor);
    }

    [Fact]
    public void Correct_OnLastStage_FinishesTheEvent()
    {
        var lastStage = RecallScheduler.Intervals.Count - 1;

        Assert.Null(_scheduler.CreateFollowUpTask(Answered(lastStage, RecallResult.Correct), Day));
    }

    [Fact]
    public void Partial_RepeatsCurrentInterval()
    {
        var followUp = _scheduler.CreateFollowUpTask(Answered(2, RecallResult.Partial), Day);

        Assert.Equal(2, followUp!.Stage);
        Assert.Equal(Day.AddDays(7), followUp.ScheduledFor);
    }

    [Fact]
    public void Incorrect_StartsOver()
    {
        var followUp = _scheduler.CreateFollowUpTask(Answered(3, RecallResult.Incorrect), Day);

        Assert.Equal(0, followUp!.Stage);
        Assert.Equal(Day.AddDays(1), followUp.ScheduledFor);
    }

    [Fact]
    public void Skipped_AsksAgainTomorrowWithSameStage()
    {
        var followUp = _scheduler.CreateFollowUpTask(Answered(3, RecallResult.Skipped), Day);

        Assert.Equal(3, followUp!.Stage);
        Assert.Equal(Day.AddDays(1), followUp.ScheduledFor);
    }

    [Fact]
    public void FollowUp_UsesDatePartOfAnswerTime()
    {
        var followUp = _scheduler.CreateFollowUpTask(Answered(0, RecallResult.Correct), Day.AddHours(22));

        Assert.Equal(Day.AddDays(3), followUp!.ScheduledFor);
    }

    [Fact]
    public void FollowUp_KeepsEventAndCreatesNewId()
    {
        var answered = Answered(0, RecallResult.Correct);

        var followUp = _scheduler.CreateFollowUpTask(answered, Day)!;

        Assert.Equal(answered.EventId, followUp.EventId);
        Assert.NotEqual(answered.Id, followUp.Id);
        Assert.Null(followUp.Result);
    }

    [Fact]
    public void FollowUp_ForUnansweredTask_Throws()
    {
        var open = new RecallTask { Id = Guid.NewGuid(), EventId = Guid.NewGuid() };

        Assert.Throws<ArgumentException>(() => _scheduler.CreateFollowUpTask(open, Day));
    }

    private static RecallTask Answered(int stage, RecallResult result) => new()
    {
        Id = Guid.NewGuid(),
        EventId = Guid.NewGuid(),
        Stage = stage,
        Result = result
    };
}
