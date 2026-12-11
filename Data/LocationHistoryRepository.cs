using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// SQLite implementation of <see cref="ILocationHistoryRepository"/>.
/// </summary>
public sealed class LocationHistoryRepository : ILocationHistoryRepository
{
    private const int MaxParametersPerQuery = 500;

    private readonly ISqliteConnectionProvider _connectionProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="LocationHistoryRepository"/> class.
    /// </summary>
    public LocationHistoryRepository(ISqliteConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider;
    }

    /// <inheritdoc />
    public async Task AddSampleAsync(LocationSample sample)
    {
        ArgumentNullException.ThrowIfNull(sample);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertAsync(sample).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LocationSample>> GetSamplesAsync(DateTime fromUtc, int maxCount)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<LocationSample>()
            .Where(s => s.TimestampUtc >= fromUtc)
            .OrderBy(s => s.TimestampUtc)
            .Take(maxCount)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<LocationSample>> GetTripSamplesAsync(Guid tripId)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<LocationSample>()
            .Where(s => s.TripId == tripId)
            .OrderBy(s => s.TimestampUtc)
            .ToListAsync()
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<DriveTrip?> GetTripAsync(Guid id)
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<DriveTrip>().Where(t => t.Id == id).FirstOrDefaultAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DriveTrip>> GetOpenTripsAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<DriveTrip>().Where(t => t.EndedAtUtc == null).ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DriveTrip>> GetTripsAsync()
    {
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        return await db.Table<DriveTrip>().OrderBy(t => t.StartedAtUtc).ToListAsync().ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<DriveTrip>> GetTripsAsync(IReadOnlyCollection<Guid> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        if (ids.Count == 0)
        {
            return [];
        }

        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var trips = new List<DriveTrip>(ids.Count);

        // Chunks keep the statements within SQLite's parameter limit for any number of trips.
        // A list instead of the chunk array: sqlite-net translates List.Contains to IN, but not the span-based array overload.
        foreach (var chunk in ids.Distinct().Chunk(MaxParametersPerQuery))
        {
            var chunkIds = chunk.ToList();
            trips.AddRange(await db.Table<DriveTrip>().Where(t => chunkIds.Contains(t.Id)).ToListAsync().ConfigureAwait(false));
        }

        return trips;
    }

    /// <inheritdoc />
    public async Task SaveTripAsync(DriveTrip trip)
    {
        ArgumentNullException.ThrowIfNull(trip);
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        await db.InsertOrReplaceAsync(trip).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> PurgeTripsEndedBeforeAsync(DateTime cutoffUtc)
    {
        // Sub-selects instead of id lists keep the statements within SQLite's parameter limit for any number of trips.
        const string ExpiredTrips = $"SELECT {nameof(DriveTrip.Id)} FROM {nameof(DriveTrip)} WHERE {nameof(DriveTrip.EndedAtUtc)} < ?";
        var db = await _connectionProvider.GetConnectionAsync().ConfigureAwait(false);
        var purged = 0;
        await db.RunInTransactionAsync(connection =>
        {
            connection.Execute(
                $"UPDATE {nameof(PlaceVisit)} SET {nameof(PlaceVisit.DriveTripId)} = NULL WHERE {nameof(PlaceVisit.DriveTripId)} IN ({ExpiredTrips})",
                cutoffUtc);
            connection.Execute($"DELETE FROM {nameof(LocationSample)} WHERE {nameof(LocationSample.TripId)} IN ({ExpiredTrips})", cutoffUtc);
            purged = connection.Execute($"DELETE FROM {nameof(DriveTrip)} WHERE {nameof(DriveTrip.EndedAtUtc)} < ?", cutoffUtc);
        }).ConfigureAwait(false);
        return purged;
    }
}
