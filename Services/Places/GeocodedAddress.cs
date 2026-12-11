namespace Erinnerfant.Services.Places;

/// <summary>Address parts of a position as returned by reverse geocoding; every part may be missing.</summary>
/// <param name="FeatureName">Name of a point of interest such as "Billa", or often just the house number.</param>
/// <param name="Thoroughfare">Street name.</param>
/// <param name="SubThoroughfare">House number.</param>
/// <param name="SubLocality">District, e.g. "Innere Stadt".</param>
/// <param name="Locality">City or village.</param>
/// <param name="PostalCode">Postal code.</param>
public sealed record GeocodedAddress(
    string? FeatureName,
    string? Thoroughfare,
    string? SubThoroughfare,
    string? SubLocality,
    string? Locality,
    string? PostalCode);
