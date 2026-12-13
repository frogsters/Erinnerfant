namespace Erinnerfant.Services.Places;

/// <summary>A geographic bounding box in degrees (issue #77), e.g. the start section of the places map.</summary>
/// <param name="South">The southern latitude.</param>
/// <param name="West">The western longitude.</param>
/// <param name="North">The northern latitude.</param>
/// <param name="East">The eastern longitude.</param>
public sealed record GeoBounds(double South, double West, double North, double East)
{
    /// <summary>Gets the center of the box.</summary>
    public GeoCoordinate Center => new((South + North) / 2, (West + East) / 2);

    /// <summary>Gets a value indicating whether <paramref name="latitude"/> and <paramref name="longitude"/> are valid degrees.</summary>
    public static bool IsValid(double latitude, double longitude) =>
        double.IsFinite(latitude) && double.IsFinite(longitude)
        && latitude is >= -90 and <= 90
        && longitude is >= -180 and <= 180;

    /// <summary>Gets the valid coordinate of <paramref name="latitude"/> and <paramref name="longitude"/>, or <c>null</c>.</summary>
    public static GeoCoordinate? TryCreate(double? latitude, double? longitude) =>
        latitude is { } lat && longitude is { } lon && IsValid(lat, lon) ? new GeoCoordinate(lat, lon) : null;

    /// <summary>
    /// Gets the box around <paramref name="points"/>, widened by <paramref name="marginMeters"/> on every side so a single
    /// place is not shown at the highest zoom; <c>null</c> without points.
    /// </summary>
    public static GeoBounds? Around(IEnumerable<GeoCoordinate> points, double marginMeters = 300)
    {
        ArgumentNullException.ThrowIfNull(points);
        var list = points.Where(p => IsValid(p.Latitude, p.Longitude)).ToList();
        if (list.Count == 0)
        {
            return null;
        }

        var south = list.Min(p => p.Latitude);
        var north = list.Max(p => p.Latitude);
        var west = list.Min(p => p.Longitude);
        var east = list.Max(p => p.Longitude);
        var latMargin = marginMeters / MetersPerDegreeLatitude;
        var middle = Math.Cos((south + north) / 2 * Math.PI / 180);
        var lonMargin = marginMeters / (MetersPerDegreeLatitude * Math.Max(middle, 0.01));
        return new GeoBounds(
            Math.Max(-90, south - latMargin),
            Math.Max(-180, west - lonMargin),
            Math.Min(90, north + latMargin),
            Math.Min(180, east + lonMargin));
    }

    /// <summary>Gets a value indicating whether the box contains <paramref name="point"/>.</summary>
    public bool Contains(GeoCoordinate point) =>
        point.Latitude >= South && point.Latitude <= North && point.Longitude >= West && point.Longitude <= East;

    private const double MetersPerDegreeLatitude = 111_320;
}
