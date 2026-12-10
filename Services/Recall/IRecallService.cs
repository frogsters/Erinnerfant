using Erinnerfant.Models;

namespace Erinnerfant.Services.Recall;

/// <summary>
/// Coordinates scheduling, loading and answering of recall tasks.
/// </summary>
public interface IRecallService
{
    /// <summary>Schedules the first recall for a newly logged event.</summary>
    Task ScheduleForNewEventAsync(Event evt);

    /// <summary>Gets all recall items due today or earlier, oldest first.</summary>
    Task<IReadOnlyList<RecallItem>> GetDueItemsAsync();

    /// <summary>Stores the answer for a task and schedules the follow-up if needed.</summary>
    Task RecordResultAsync(RecallTask task, RecallResult result);
}
