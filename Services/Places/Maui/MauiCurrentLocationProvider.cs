using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Places.Maui;

/// <summary><see cref="ICurrentLocationProvider"/> backed by MAUI <see cref="IGeolocation"/>.</summary>
public sealed class MauiCurrentLocationProvider : ICurrentLocationProvider
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ApproximateTimeout = TimeSpan.FromSeconds(8);

    private readonly IGeolocation _geolocation;
    private readonly ILocationPermissionService _permissions;
    private readonly ILogger<MauiCurrentLocationProvider> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiCurrentLocationProvider"/> class.
    /// </summary>
    public MauiCurrentLocationProvider(IGeolocation geolocation, ILocationPermissionService permissions, ILogger<MauiCurrentLocationProvider> logger)
    {
        _geolocation = geolocation;
        _permissions = permissions;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<GeoCoordinate?> GetApproximateLocationAsync(CancellationToken cancellationToken = default)
    {
        if (_permissions.GetState() == LocationPermissionState.Denied)
        {
            return null;
        }

        try
        {
            var location = await _geolocation.GetLastKnownLocationAsync()
                ?? await _geolocation.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Medium, ApproximateTimeout), cancellationToken);
            return location is null ? null : new GeoCoordinate(location.Latitude, location.Longitude);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Approximate position unavailable");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<GeoCoordinate?> GetCurrentLocationAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            if (_permissions.GetState() == LocationPermissionState.Denied
                && await _permissions.RequestForegroundAsync() == LocationPermissionState.Denied)
            {
                return null;
            }

            var location = await _geolocation.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Best, Timeout), cancellationToken)
                ?? await _geolocation.GetLastKnownLocationAsync();
            return location is null ? null : new GeoCoordinate(location.Latitude, location.Longitude);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Current position unavailable");
            return null;
        }
    }
}
