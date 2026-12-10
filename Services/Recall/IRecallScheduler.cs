using Erinnerfant.Models;

namespace Erinnerfant.Services.Recall;

/// <summary>
/// Pure spaced-repetition rules deciding when an event is asked again.
/// </summary>
public interface IRecallScheduler
{
    /// <summary>Creates the first recall task for a newly logged event.</summary>
    /// <param name="evt">The logged event.</param>
    RecallTask CreateInitialTask(Event evt);

    /// <summary>
    /// Creates the follow-up task after <paramref name="completed"/> was answered,
    /// or <c>null</c> when the event is considered learned.
    /// </summary>
    /// <param name="completed">The answered task; <see cref="RecallTask.Result"/> must be set.</param>
    /// <param name="answeredOn">Day on which the task was answered.</param>
    RecallTask? CreateFollowUpTask(RecallTask completed, DateTime answeredOn);
}
