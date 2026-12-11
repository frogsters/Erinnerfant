using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Emergency.Maui;

/// <summary>
/// <see cref="IEmergencyLocationProvider"/> on MAUI <see cref="IGeolocation"/> for platforms other than Android.
/// </summary>
/// <remarks>
/// iOS only refreshes the position while the app is in the foreground, which is the case right after the
/// help button was tapped; otherwise the last known position is used.
/// </remarks>
public sealed class MauiEmergencyLocationProvider : IEmergencyLocationProvider
{
    private readonly IGeolocation _geolocation;
    private readonly ILogger<MauiEmergencyLocationProvider> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiEmergencyLocationProvider"/> class.
    /// </summary>
    public MauiEmergencyLocationProvider(IGeolocation geolocation, ILogger<MauiEmergencyLocationProvider> logger)
    {
        _geolocation = geolocation;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<EmergencyLocation?> GetLocationAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>);
            if (status != PermissionStatus.Granted)
            {
                _logger.LogWarning("No location permission: help request without position");
                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Checking the location permission failed");
            return null;
        }

        try
        {
            var fresh = await _geolocation.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.Best, timeout), cancellationToken);
            if (fresh is not null)
            {
                return ToEmergencyLocation(fresh, isLastKnown: false);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            _logger.LogInformation(ex, "No fresh position, using the last known one");
        }

        try
        {
            var lastKnown = await _geolocation.GetLastKnownLocationAsync();
            return lastKnown is null ? null : ToEmergencyLocation(lastKnown, isLastKnown: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Position for the help request unavailable");
            return null;
        }
    }

    private static EmergencyLocation ToEmergencyLocation(Location location, bool isLastKnown) => new(
        new GeoCoordinate(location.Latitude, location.Longitude), location.Accuracy, location.Timestamp, isLastKnown);
}
