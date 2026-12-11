using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IPersonRepository"/>.
/// </summary>
public sealed class PersonRepository : IPersonRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PersonRepository"/> class.
    /// </summary>
    public PersonRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<Person?> GetPrimaryPersonAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Person>().Where(p => p.IsPrimaryUser).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Person>> GetPeopleAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var people = await db.Table<Person>().ToListAsync().ConfigureAwait(false);
        return people
            .OrderByDescending(p => p.IsPrimaryUser)
            .ThenBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<Person?> GetPersonAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Person>().Where(p => p.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SavePersonAsync(Person person)
    {
        ArgumentNullException.ThrowIfNull(person);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(person).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeletePersonAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var person = await db.Table<Person>().Where(p => p.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
        if (person is null)
        {
            return;
        }

        if (person.IsPrimaryUser)
        {
            throw new InvalidOperationException("The primary user cannot be deleted.");
        }

        await db.DeleteAsync<Person>(id).ConfigureAwait(false);
    }
}
