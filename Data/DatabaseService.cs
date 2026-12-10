using Erinnerfant.Models;
using SQLite;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite database service for local-first storage.
/// </summary>
public class DatabaseService
{
    private SQLiteAsyncConnection? _database;

    private async Task InitAsync()
    {
        if (_database != null)
            return;

        var path = Path.Combine(FileSystem.AppDataDirectory, "erinnerfant.db3");
        _database = new SQLiteAsyncConnection(path);

        await _database.CreateTableAsync<Person>();
        await _database.CreateTableAsync<Event>();
        await _database.CreateTableAsync<Appointment>();
        await _database.CreateTableAsync<RecallTask>();
    }

    public async Task<Person?> GetPrimaryPersonAsync()
    {
        await InitAsync();
        return await _database!.Table<Person>().Where(p => p.IsPrimaryUser).FirstOrDefaultAsync();
    }

    public async Task SavePersonAsync(Person person)
    {
        await InitAsync();
        await _database!.InsertOrReplaceAsync(person);
    }

    public async Task SaveEventAsync(Event evt)
    {
        await InitAsync();
        await _database!.InsertAsync(evt);
    }

    public async Task<List<Event>> GetEventsForDateAsync(DateTime date)
    {
        await InitAsync();
        var start = date.Date;
        var end = start.AddDays(1);
        return await _database!.Table<Event>()
            .Where(e => e.Date >= start && e.Date < end)
            .ToListAsync();
    }
}
