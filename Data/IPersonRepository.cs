using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence for the people of the household, see <see cref="Person"/>.
/// </summary>
public interface IPersonRepository
{
    /// <summary>Gets the primary user of the app, or <c>null</c> if setup has not been completed.</summary>
    Task<Person?> GetPrimaryPersonAsync();

    /// <summary>Gets all people, the primary user first, then ordered by name.</summary>
    Task<IReadOnlyList<Person>> GetPeopleAsync();

    /// <summary>Gets a person by id, or <c>null</c> if it does not exist.</summary>
    Task<Person?> GetPersonAsync(Guid id);

    /// <summary>Inserts or updates a person.</summary>
    Task SavePersonAsync(Person person);

    /// <summary>Deletes a person; unknown ids are ignored.</summary>
    /// <exception cref="InvalidOperationException">The person is the primary user, who cannot be deleted.</exception>
    Task DeletePersonAsync(Guid id);
}
