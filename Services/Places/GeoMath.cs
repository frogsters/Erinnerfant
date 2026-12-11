namespace Erinnerfant.Services.Places;

/// <summary>
/// Distance calculations on the earth's surface, precise enough for places within a city.
/// </summary>
public static class GeoMath
{
    /// <summary>Mean earth radius in meters.</summary>
    public const double EarthRadiusMeters = 6_371_000;

    /// <summary>Gets the great-circle distance between two positions in meters (haversine formula).</summary>
    public static double DistanceMeters(GeoCoordinate from, GeoCoordinate to)
    {
        var dLat = ToRadians(to.Latitude - from.Latitude);
        var dLon = ToRadians(to.Longitude - from.Longitude);
        var a = Math.Pow(Math.Sin(dLat / 2), 2)
            + (Math.Cos(ToRadians(from.Latitude)) * Math.Cos(ToRadians(to.Latitude)) * Math.Pow(Math.Sin(dLon / 2), 2));
        return 2 * EarthRadiusMeters * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Gets the arithmetic center of positions that lie close together; not suited for continents.</summary>
    /// <exception cref="ArgumentException"><paramref name="points"/> is empty.</exception>
    public static GeoCoordinate Center(IReadOnlyCollection<GeoCoordinate> points)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (points.Count == 0)
        {
            throw new ArgumentException("At least one position is required.", nameof(points));
        }

        return new GeoCoordinate(points.Average(p => p.Latitude), points.Average(p => p.Longitude));
    }

    private static double ToRadians(double degrees) => degrees * Math.PI / 180;
}
