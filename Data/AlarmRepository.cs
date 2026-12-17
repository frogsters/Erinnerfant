using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IAlarmRepository"/>.
/// </summary>
public sealed class AlarmRepository : IAlarmRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="AlarmRepository"/> class.
    /// </summary>
    public AlarmRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<List<Alarm>> GetAllAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Alarm>().ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<Alarm?> GetAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Alarm>().Where(a => a.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveAsync(IEnumerable<Alarm> alarms)
    {
        ArgumentNullException.ThrowIfNull(alarms);
        var list = alarms.ToList();
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            foreach (var alarm in list)
            {
                connection.InsertOrReplace(alarm);
            }
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeleteAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.DeleteAsync<Alarm>(id).ConfigureAwait(false);
    }
}
