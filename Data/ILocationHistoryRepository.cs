using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the raw location data: <see cref="LocationSample"/>s and <see cref="DriveTrip"/>s.
/// </summary>
public interface ILocationHistoryRepository
{
    /// <summary>Inserts a raw position.</summary>
    Task AddSampleAsync(LocationSample sample);

    /// <summary>Gets up to <paramref name="maxCount"/> raw positions measured at or after <paramref name="fromUtc"/>, oldest first.</summary>
    Task<IReadOnlyList<LocationSample>> GetSamplesAsync(DateTime fromUtc, int maxCount);

    /// <summary>Gets the raw positions of a trip, oldest first.</summary>
    Task<IReadOnlyList<LocationSample>> GetTripSamplesAsync(Guid tripId);

    /// <summary>Gets a trip by id, or <c>null</c> if it does not exist.</summary>
    Task<DriveTrip?> GetTripAsync(Guid id);

    /// <summary>Gets the trips that have not ended, e.g. because the app was closed during a trip.</summary>
    Task<IReadOnlyList<DriveTrip>> GetOpenTripsAsync();

    /// <summary>Gets all trips ordered by start.</summary>
    Task<IReadOnlyList<DriveTrip>> GetTripsAsync();

    /// <summary>Gets the trips with the given ids; unknown ids are skipped.</summary>
    Task<IReadOnlyList<DriveTrip>> GetTripsAsync(IReadOnlyCollection<Guid> ids);

    /// <summary>Inserts or updates a trip.</summary>
    Task SaveTripAsync(DriveTrip trip);

    /// <summary>
    /// Deletes the trips that ended before <paramref name="cutoffUtc"/> together with their raw positions
    /// in one transaction. Visits referring to them are kept and only unlinked.
    /// </summary>
    /// <returns>The number of deleted trips.</returns>
    Task<int> PurgeTripsEndedBeforeAsync(DateTime cutoffUtc);
}
