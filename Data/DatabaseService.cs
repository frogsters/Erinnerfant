using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IDatabaseService"/> storing all data locally on the device.
/// </summary>
public sealed class DatabaseService : IDatabaseService
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DatabaseService"/> class.
    /// </summary>
    public DatabaseService(ISqliteConnectionProvider connectionProvider)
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
    public async Task SavePersonAsync(Person person)
    {
        ArgumentNullException.ThrowIfNull(person);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(person).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveEventAsync(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(evt).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetEventsForDateAsync(DateTime date)
    {
        var start = date.Date;
        var end = start.AddDays(1);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Event>()
            .Where(e => e.Date >= start && e.Date < end)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(DateTime from, DateTime to)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Appointment>()
            .Where(a => a.DateTime >= from && a.DateTime < to)
            .OrderBy(a => a.DateTime)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Event?> GetEventAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Event>().Where(e => e.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Event?> GetEventBySourceReferenceAsync(EventSource source, Guid referenceId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Event>()
            .Where(e => e.Source == source && e.SourceReferenceId == referenceId)
            .FirstOrDefaultAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteEventAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            connection.Table<RecallTask>().Delete(t => t.EventId == id);
            connection.Delete<Event>(id);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveRecallTaskAsync(RecallTask task)
    {
        ArgumentNullException.ThrowIfNull(task);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(task).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<RecallTask>> GetDueRecallTasksAsync(DateTime asOf)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<RecallTask>()
            .Where(t => t.Result == null && t.ScheduledFor <= asOf)
            .OrderBy(t => t.ScheduledFor)
            .ToListAsync()
            .ConfigureAwait(false);
    }
}
