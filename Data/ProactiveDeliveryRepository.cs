using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IProactiveDeliveryRepository"/>.
/// </summary>
public sealed class ProactiveDeliveryRepository : IProactiveDeliveryRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveDeliveryRepository"/> class.
    /// </summary>
    public ProactiveDeliveryRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task AddAsync(ProactiveDelivery delivery)
    {
        ArgumentNullException.ThrowIfNull(delivery);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(delivery).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ProactiveDelivery>> GetSinceAsync(DateTime fromUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveDelivery>()
            .Where(d => d.DeliveredAtUtc >= fromUtc)
            .OrderBy(d => d.DeliveredAtUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> PurgeBeforeAsync(DateTime cutoffUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<ProactiveDelivery>().DeleteAsync(d => d.DeliveredAtUtc < cutoffUtc).ConfigureAwait(false);
    }
}
