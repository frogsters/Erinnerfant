using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Rules that assign stays to clusters and places and decide when a place is suggested.
/// </summary>
public static class PlaceSuggestionPolicy
{
    /// <summary>Gets the cluster nearest to <paramref name="position"/> within <paramref name="radiusMeters"/>, or <c>null</c>.</summary>
    public static LocationCluster? FindCluster(IEnumerable<LocationCluster> clusters, GeoCoordinate position, double radiusMeters)
    {
        ArgumentNullException.ThrowIfNull(clusters);
        return clusters
            .Select(c => (Cluster: c, Distance: GeoMath.DistanceMeters(new GeoCoordinate(c.Latitude, c.Longitude), position)))
            .Where(c => c.Distance <= radiusMeters)
            .OrderBy(c => c.Distance)
            .Select(c => c.Cluster)
            .FirstOrDefault();
    }

    /// <summary>
    /// Gets the place whose radius contains <paramref name="position"/>, the nearest one if several do, or
    /// <c>null</c>. Dismissed places count, so their locations stay suppressed; the vehicle never does.
    /// </summary>
    public static Place? FindCoveringPlace(IEnumerable<Place> places, GeoCoordinate position)
    {
        ArgumentNullException.ThrowIfNull(places);
        return places
            .Where(p => p.Source != PlaceSource.Vehicle && p.HasCoordinates)
            .Select(p => (Place: p, Distance: GeoMath.DistanceMeters(new GeoCoordinate(p.Latitude!.Value, p.Longitude!.Value), position)))
            .Where(p => p.Distance <= p.Place.RadiusMeters)
            .OrderBy(p => p.Distance)
            .Select(p => p.Place)
            .FirstOrDefault();
    }

    /// <summary>
    /// Decides what a cluster that just got a visit leads to: a suppressed cluster or a location inside a
    /// dismissed place is never suggested; a location of an existing place counts for that place;
    /// otherwise a place is suggested from <see cref="PlaceDetectionOptions.SuggestionVisitCount"/> visits.
    /// </summary>
    /// <param name="cluster">The cluster, with the new visit already counted.</param>
    /// <param name="places">All places including dismissed ones.</param>
    /// <param name="options">Detection thresholds.</param>
    public static PlaceDecision Decide(LocationCluster cluster, IReadOnlyCollection<Place> places, PlaceDetectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(cluster);
        ArgumentNullException.ThrowIfNull(places);
        ArgumentNullException.ThrowIfNull(options);

        var linked = cluster.PlaceId is { } placeId ? places.FirstOrDefault(p => p.Id == placeId) : null;
        if (cluster.IsSuppressed)
        {
            return new PlaceDecision(PlaceDecisionKind.Suppress, linked);
        }

        var place = linked ?? FindCoveringPlace(places, new GeoCoordinate(cluster.Latitude, cluster.Longitude));
        if (place is not null)
        {
            return new PlaceDecision(place.Status == PlaceStatus.Dismissed ? PlaceDecisionKind.Suppress : PlaceDecisionKind.LinkToPlace, place);
        }

        return cluster.VisitCount >= options.SuggestionVisitCount
            ? new PlaceDecision(PlaceDecisionKind.Suggest)
            : new PlaceDecision(PlaceDecisionKind.Collect);
    }
}
