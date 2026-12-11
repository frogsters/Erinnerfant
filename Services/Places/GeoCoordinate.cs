namespace Erinnerfant.Services.Places;

/// <summary>A position on earth in degrees (WGS 84).</summary>
/// <param name="Latitude">Latitude in degrees, -90 to 90.</param>
/// <param name="Longitude">Longitude in degrees, -180 to 180.</param>
public readonly record struct GeoCoordinate(double Latitude, double Longitude)
{
    /// <summary>Gets a value indicating whether both values lie within their valid ranges.</summary>
    public bool IsValid => Latitude is >= -90 and <= 90 && Longitude is >= -180 and <= 180
        && double.IsFinite(Latitude) && double.IsFinite(Longitude);
}
