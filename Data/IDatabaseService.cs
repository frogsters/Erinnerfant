using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence for people, events and recall tasks.
/// </summary>
public interface IDatabaseService
{
    /// <summary>Gets the primary user of the app, or <c>null</c> if setup has not been completed.</summary>
    Task<Person?> GetPrimaryPersonAsync();

    /// <summary>Inserts or updates a person.</summary>
    Task SavePersonAsync(Person person);

    /// <summary>Inserts a new event.</summary>
    Task SaveEventAsync(Event evt);

    /// <summary>Gets all events logged on the given calendar day.</summary>
    Task<IReadOnlyList<Event>> GetEventsForDateAsync(DateTime date);
}
