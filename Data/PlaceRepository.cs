using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="IPlaceRepository"/>.
/// </summary>
public sealed class PlaceRepository : IPlaceRepository
{
    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="PlaceRepository"/> class.
    /// </summary>
    public PlaceRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Place>> GetPlacesAsync(bool includeDismissed = false)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var query = db.Table<Place>();
        if (!includeDismissed)
        {
            query = query.Where(p => p.Status != PlaceStatus.Dismissed);
        }

        var places = await query.ToListAsync().ConfigureAwait(false);
        return places.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public async Task<Place?> GetPlaceAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<Place>().Where(p => p.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Place>> GetVehiclesAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var vehicles = await db.Table<Place>()
            .Where(p => p.Source == PlaceSource.Vehicle && p.Status != PlaceStatus.Dismissed)
            .ToListAsync()
            .ConfigureAwait(false);
        return vehicles.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    /// <inheritdoc />
    public async Task SavePlaceAsync(Place place)
    {
        ArgumentNullException.ThrowIfNull(place);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(place).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task DeletePlaceAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            connection.Execute($"UPDATE {nameof(LocationCluster)} SET {nameof(LocationCluster.PlaceId)} = NULL WHERE {nameof(LocationCluster.PlaceId)} = ?", id);
            connection.Execute($"UPDATE {nameof(PlaceVisit)} SET {nameof(PlaceVisit.PlaceId)} = NULL WHERE {nameof(PlaceVisit.PlaceId)} = ?", id);
            connection.Execute($"UPDATE {nameof(DriveTrip)} SET {nameof(DriveTrip.VehiclePlaceId)} = NULL WHERE {nameof(DriveTrip.VehiclePlaceId)} = ?", id);
            connection.Delete<Place>(id);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LocationCluster>> GetClustersAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<LocationCluster>().ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<LocationCluster?> GetClusterOfPlaceAsync(Guid placeId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<LocationCluster>().Where(c => c.PlaceId == placeId).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveClusterAsync(LocationCluster cluster)
    {
        ArgumentNullException.ThrowIfNull(cluster);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(cluster).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task SaveVisitAsync(PlaceVisit visit, LocationCluster? cluster, Place? place)
    {
        ArgumentNullException.ThrowIfNull(visit);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.RunInTransactionAsync(connection =>
        {
            if (cluster is not null)
            {
                connection.InsertOrReplace(cluster);
            }

            if (place is not null)
            {
                connection.InsertOrReplace(place);
            }

            connection.Insert(visit);
        }).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PlaceVisit>> GetVisitsAsync(DateTime fromUtc, DateTime toUtc)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<PlaceVisit>()
            .Where(v => v.ArrivedAtUtc >= fromUtc && v.ArrivedAtUtc < toUtc)
            .OrderBy(v => v.ArrivedAtUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }
}
