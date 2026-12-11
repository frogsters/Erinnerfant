using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence for events, appointments and recall tasks.
/// </summary>
public interface IDatabaseService
{
    /// <summary>Inserts a new event.</summary>
    Task SaveEventAsync(Event evt);

    /// <summary>Updates an existing event; its recall tasks are kept.</summary>
    Task UpdateEventAsync(Event evt);

    /// <summary>Gets all events logged on the given calendar day.</summary>
    Task<IReadOnlyList<Event>> GetEventsForDateAsync(DateTime date);

    /// <summary>Gets locally stored appointments in the range [<paramref name="from"/>, <paramref name="to"/>), ordered by time.</summary>
    Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(DateTime from, DateTime to);

    /// <summary>Gets an event by id, or <c>null</c> if it does not exist.</summary>
    Task<Event?> GetEventAsync(Guid id);

    /// <summary>Gets the event derived from the given entity, or <c>null</c> if there is none.</summary>
    /// <param name="source">Source of the derived event.</param>
    /// <param name="referenceId">Id of the entity, see <see cref="Event.SourceReferenceId"/>.</param>
    Task<Event?> GetEventBySourceReferenceAsync(EventSource source, Guid referenceId);

    /// <summary>Deletes an event together with all of its recall tasks.</summary>
    Task DeleteEventAsync(Guid id);

    /// <summary>Inserts or updates a recall task.</summary>
    Task SaveRecallTaskAsync(RecallTask task);

    /// <summary>Gets all open recall tasks scheduled on or before <paramref name="asOf"/>, oldest first.</summary>
    Task<IReadOnlyList<RecallTask>> GetDueRecallTasksAsync(DateTime asOf);
}
