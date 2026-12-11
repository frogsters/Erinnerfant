using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IEmergencyAlertRepository"/>.
/// </summary>
public sealed class EmergencyAlertRepository : IEmergencyAlertRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencyAlertRepository"/> class.
    /// </summary>
    public EmergencyAlertRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task SaveAsync(EmergencyAlertRecord alert)
    {
        ArgumentNullException.ThrowIfNull(alert);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(alert).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<EmergencyAlertRecord?> GetAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<EmergencyAlertRecord>().Where(a => a.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmergencyAlertRecord>> GetRecentAsync(int maxCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(maxCount);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<EmergencyAlertRecord>()
            .OrderByDescending(a => a.CreatedAtUtc)
            .Take(maxCount)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EmergencyAlertRecord>> GetQueuedAsync(DateTime sinceUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<EmergencyAlertRecord>()
            .Where(a => a.Status == EmergencyAlertStatus.QueuedOffline && a.CreatedAtUtc >= sinceUtc)
            .OrderBy(a => a.CreatedAtUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }
}
