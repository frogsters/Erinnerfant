using Erinnerfant.Models;

namespace Erinnerfant.Services.Recall;

/// <summary>
/// Default spaced-repetition schedule with growing intervals of 1, 3, 7, 14, 30 and 60 days.
/// </summary>
/// <remarks>
/// <see cref="RecallResult.Correct"/> moves to the next interval, <see cref="RecallResult.Partial"/>
/// repeats the current one, <see cref="RecallResult.Incorrect"/> starts over and
/// <see cref="RecallResult.Skipped"/> asks again the next day without changing the stage.
/// </remarks>
public sealed class RecallScheduler : IRecallScheduler
{
    private static readonly int[] IntervalDays = { 1, 3, 7, 14, 30, 60 };

    /// <summary>Gets the interval in days for each stage.</summary>
    public static IReadOnlyList<int> Intervals => IntervalDays;

    /// <inheritdoc />
    public RecallTask CreateInitialTask(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        return CreateTask(evt.Id, evt.Date.Date, stage: 0);
    }

    /// <inheritdoc />
    public RecallTask? CreateFollowUpTask(RecallTask completed, DateTime answeredOn)
    {
        ArgumentNullException.ThrowIfNull(completed);
        if (completed.Result is not { } result)
        {
            throw new ArgumentException("The task has not been answered yet.", nameof(completed));
        }

        var day = answeredOn.Date;
        switch (result)
        {
            case RecallResult.Correct:
                var next = completed.Stage + 1;
                return next < IntervalDays.Length ? CreateTask(completed.EventId, day, next) : null;
            case RecallResult.Partial:
                return CreateTask(completed.EventId, day, completed.Stage);
            case RecallResult.Incorrect:
                return CreateTask(completed.EventId, day, stage: 0);
            case RecallResult.Skipped:
                return new RecallTask
                {
                    Id = Guid.NewGuid(),
                    EventId = completed.EventId,
                    Stage = completed.Stage,
                    ScheduledFor = day.AddDays(1)
                };
            default:
                throw new ArgumentOutOfRangeException(nameof(completed), result, "Unknown recall result.");
        }
    }

    private static RecallTask CreateTask(Guid eventId, DateTime baseDay, int stage) => new()
    {
        Id = Guid.NewGuid(),
        EventId = eventId,
        Stage = stage,
        ScheduledFor = baseDay.AddDays(IntervalDays[stage])
    };
}
