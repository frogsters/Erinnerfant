using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

internal sealed class FakePlaceGeocoder : IPlaceGeocoder
{
    public GeocodedAddress? Address { get; set; }

    public GeoCoordinate? Coordinate { get; set; }

    public bool Throws { get; set; }

    public int ReverseCalls { get; private set; }

    public Task<GeocodedAddress?> ReverseGeocodeAsync(GeoCoordinate position, CancellationToken cancellationToken = default)
    {
        ReverseCalls++;
        return Throws ? throw new InvalidOperationException("Geocoder offline") : Task.FromResult(Address);
    }

    public Task<GeoCoordinate?> GeocodeAddressAsync(string address, CancellationToken cancellationToken = default) =>
        Task.FromResult(Coordinate);
}
