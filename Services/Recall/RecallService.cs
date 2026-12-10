using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Recall;

/// <summary>
/// Default <see cref="IRecallService"/> combining <see cref="IRecallScheduler"/> with local persistence.
/// </summary>
public sealed class RecallService : IRecallService
{
    private readonly IDatabaseService _database;
    private readonly IRecallScheduler _scheduler;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<RecallService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="RecallService"/> class.
    /// </summary>
    public RecallService(
        IDatabaseService database,
        IRecallScheduler scheduler,
        TimeProvider timeProvider,
        ILogger<RecallService> logger)
    {
        _database = database;
        _scheduler = scheduler;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime Today => _timeProvider.GetLocalNow().Date;

    /// <inheritdoc />
    public async Task ScheduleForNewEventAsync(Event evt)
    {
        var task = _scheduler.CreateInitialTask(evt);
        await _database.SaveRecallTaskAsync(task);
        _logger.LogDebug("Recall for event {EventId} scheduled on {Date:d}", evt.Id, task.ScheduledFor);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecallItem>> GetDueItemsAsync()
    {
        var tasks = await _database.GetDueRecallTasksAsync(Today);
        var items = new List<RecallItem>(tasks.Count);

        foreach (var task in tasks)
        {
            var evt = await _database.GetEventAsync(task.EventId);
            if (evt is null)
            {
                _logger.LogWarning("Recall task {TaskId} references missing event {EventId}", task.Id, task.EventId);
                continue;
            }

            items.Add(new RecallItem(task, evt));
        }

        return items;
    }

    /// <inheritdoc />
    public async Task RecordResultAsync(RecallTask task, RecallResult result)
    {
        ArgumentNullException.ThrowIfNull(task);

        task.Result = result;
        task.CompletedAt = _timeProvider.GetLocalNow().DateTime;
        await _database.SaveRecallTaskAsync(task);

        var followUp = _scheduler.CreateFollowUpTask(task, Today);
        if (followUp is not null)
        {
            await _database.SaveRecallTaskAsync(followUp);
        }

        _logger.LogInformation(
            "Recall task {TaskId} answered with {Result}; next on {Next}",
            task.Id,
            result,
            followUp?.ScheduledFor.ToString("d") ?? "none");
    }
}
