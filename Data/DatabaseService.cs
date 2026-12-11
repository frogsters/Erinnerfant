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
    public async Task SaveEventAsync(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(evt).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task UpdateEventAsync(Event evt)
    {
        ArgumentNullException.ThrowIfNull(evt);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var updated = await db.UpdateAsync(evt).ConfigureAwait(false);
        if (updated == 0)
        {
            throw new KeyNotFoundException($"Event {evt.Id} does not exist.");
        }
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<Event>> GetEventsForDateAsync(DateTime date) =>
        GetEventsAsync(date.Date, date.Date.AddDays(1));

    /// <inheritdoc />
    public async Task<IReadOnlyList<Event>> GetEventsAsync(DateTime fromDate, DateTime toDate)
    {
        var start = fromDate.Date;
        var end = toDate.Date;
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Event>()
            .Where(e => e.Date >= start && e.Date < end)
            .OrderBy(e => e.Date)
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
