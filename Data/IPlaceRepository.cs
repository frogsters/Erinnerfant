using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence of the condensed place data: <see cref="Place"/>s, <see cref="LocationCluster"/>s
/// and <see cref="PlaceVisit"/>s. None of it is affected by the raw data retention.
/// </summary>
public interface IPlaceRepository
{
    /// <summary>Gets the places ordered by name; dismissed places only if <paramref name="includeDismissed"/>.</summary>
    Task<IReadOnlyList<Place>> GetPlacesAsync(bool includeDismissed = false);

    /// <summary>Gets a place by id, or <c>null</c> if it does not exist.</summary>
    Task<Place?> GetPlaceAsync(Guid id);

    /// <summary>Gets the vehicle places of the household ordered by name; empty if no vehicle is configured.</summary>
    Task<IReadOnlyList<Place>> GetVehiclesAsync();

    /// <summary>Inserts or updates a place.</summary>
    Task SavePlaceAsync(Place place);

    /// <summary>
    /// Deletes a place for good; clusters, visits and trips referring to it are kept and unlinked.
    /// </summary>
    Task DeletePlaceAsync(Guid id);

    /// <summary>Gets all clusters.</summary>
    Task<IReadOnlyList<LocationCluster>> GetClustersAsync();

    /// <summary>Gets the cluster a place belongs to, or <c>null</c>.</summary>
    Task<LocationCluster?> GetClusterOfPlaceAsync(Guid placeId);

    /// <summary>Inserts or updates a cluster.</summary>
    Task SaveClusterAsync(LocationCluster cluster);

    /// <summary>
    /// Stores a visit together with the updated cluster and place in one transaction, so visit counts
    /// never diverge from the visits.
    /// </summary>
    /// <param name="visit">The new visit.</param>
    /// <param name="cluster">The cluster of a stay, or <c>null</c> for a vehicle trip.</param>
    /// <param name="place">The visited place, or <c>null</c>.</param>
    Task SaveVisitAsync(PlaceVisit visit, LocationCluster? cluster, Place? place);

    /// <summary>Gets the visits that started in [<paramref name="fromUtc"/>, <paramref name="toUtc"/>), oldest first.</summary>
    Task<IReadOnlyList<PlaceVisit>> GetVisitsAsync(DateTime fromUtc, DateTime toUtc);
}
