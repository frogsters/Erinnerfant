using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places.Maui;

/// <summary><see cref="IPlaceGeocoder"/> backed by MAUI <see cref="IGeocoding"/>.</summary>
public sealed class MauiPlaceGeocoder : IPlaceGeocoder
{
    private readonly IGeocoding _geocoding;
    private readonly ILogger<MauiPlaceGeocoder> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiPlaceGeocoder"/> class.
    /// </summary>
    public MauiPlaceGeocoder(IGeocoding geocoding, ILogger<MauiPlaceGeocoder> logger)
    {
        _geocoding = geocoding;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GeocodedAddress?> ReverseGeocodeAsync(GeoCoordinate position, CancellationToken cancellationToken = default)
    {
        try
        {
            var placemarks = await _geocoding.GetPlacemarksAsync(position.Latitude, position.Longitude).WaitAsync(cancellationToken);
            return placemarks?.FirstOrDefault() is { } p
                ? new GeocodedAddress(p.FeatureName, p.Thoroughfare, p.SubThoroughfare, p.SubLocality, p.Locality, p.PostalCode)
                : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "Reverse geocoding unavailable");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<GeoCoordinate?> GeocodeAddressAsync(string address, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        try
        {
            var locations = await _geocoding.GetLocationsAsync(address.Trim()).WaitAsync(cancellationToken);
            return locations?.FirstOrDefault() is { } location
                ? new GeoCoordinate(location.Latitude, location.Longitude)
                : null;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogInformation(ex, "Address search unavailable");
            return null;
        }
    }
}
