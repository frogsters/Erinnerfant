namespace Erinnerfant.Services.Places;

/// <summary>
/// Converts between positions and addresses with the platform geocoder, which usually needs internet access.
/// </summary>
public interface IPlaceGeocoder
{
    /// <summary>Gets the address parts of a position; <c>null</c> when offline or unavailable. Never throws.</summary>
    Task<GeocodedAddress?> ReverseGeocodeAsync(GeoCoordinate position, CancellationToken cancellationToken = default);

    /// <summary>Gets the position of an address; <c>null</c> if it is unknown, offline or unavailable. Never throws.</summary>
    Task<GeoCoordinate?> GeocodeAddressAsync(string address, CancellationToken cancellationToken = default);
}
