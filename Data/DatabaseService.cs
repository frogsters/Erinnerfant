using Erinnerfant.Models;
using Microsoft.Extensions.Logging;
using SQLite;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IDatabaseService"/> storing all data locally on the device.
/// </summary>
public sealed class DatabaseService : IDatabaseService, IAsyncDisposable
{
    private const string DatabaseFileName = "erinnerfant.db3";

    private readonly ILogger<DatabaseService> _logger;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseService"/> class.
    /// </summary>
    public DatabaseService(ILogger<DatabaseService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Person?> GetPrimaryPersonAsync()
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Person>().Where(p => p.IsPrimaryUser).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SavePersonAsync(Person person)
    {
        ArgumentNullException.ThrowIfNull(person);
        var db = await GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(person).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveEventAsync(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        var db = await GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(evt).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetEventsForDateAsync(DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Event>()
            .Where(e => e.Date >= start && e.Date < end)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(DateTime from, DateTime to)
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Appointment>()
            .Where(a => a.DateTime >= from && a.DateTime < to)
            .OrderBy(a => a.DateTime)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Event?> GetEventAsync(Guid id)
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Event>().Where(e => e.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveRecallTaskAsync(RecallTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        var db = await GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(task).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecallTask>> GetDueRecallTasksAsync(DateTime asOf)
    {
        var db = await GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<RecallTask>()
            .Where(t => t.Result == null && t.ScheduledFor <= asOf)
            .OrderBy(t => t.ScheduledFor)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
        {
            await _connection.CloseAsync().ConfigureAwait(false);
            _connection = null;
        }

        _initLock.Dispose();
    }

    private async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_connection is not null)
        {
            return _connection;
        }

        await _initLock.WaitAsync().ConfigureAwait(false);
        try
        {
            if (_connection is not null)
            {
                return _connection;
            }

            var path = Path.Combine(FileSystem.AppDataDirectory, DatabaseFileName);
            var connection = new SQLiteAsyncConnection(path);

            await connection.CreateTableAsync<Person>().ConfigureAwait(false);
            await connection.CreateTableAsync<Event>().ConfigureAwait(false);
            await connection.CreateTableAsync<Appointment>().ConfigureAwait(false);
            await connection.CreateTableAsync<RecallTask>().ConfigureAwait(false);

            _logger.LogInformation("Database initialized at {Path}", path);
            _connection = connection;
            return connection;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize database");
            throw;
        }
        finally
        {
            _initLock.Release();
        }
    }
}
