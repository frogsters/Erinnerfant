using Android.Content;
using Android.Locations;
using Android.OS;
using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Places;
using Java.Util.Functions;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using AndroidLocation = Android.Locations.Location;

namespace Erinnerfant.Platforms.Android.Services.Emergency;

/// <summary>
/// <see cref="IEmergencyLocationProvider"/> on the Android <see cref="LocationManager"/>: the newest last known
/// position of the fused (Android 12+), GPS and network providers is available even with the screen off; a
/// fresh fix replaces it when it arrives within the timeout.
/// </summary>
public sealed class AndroidEmergencyLocationProvider : IEmergencyLocationProvider
{
    private readonly ILocationPermissionService _permissions;
    private readonly ILogger<AndroidEmergencyLocationProvider> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidEmergencyLocationProvider"/> class.
    /// </summary>
    public AndroidEmergencyLocationProvider(ILocationPermissionService permissions, ILogger<AndroidEmergencyLocationProvider> logger)
    {
        _permissions = permissions;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<EmergencyLocation?> GetLocationAsync(TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        try
        {
            if (_permissions.GetState() == LocationPermissionState.Denied)
            {
                _logger.LogWarning("No location permission: help request without position");
                return null;
            }

            if (AndroidApplication.Context.GetSystemService(Context.LocationService) is not LocationManager manager)
            {
                return null;
            }

            var providers = GetProviders(manager);
            var fresh = await GetFreshLocationAsync(manager, providers, timeout, cancellationToken);
            if (fresh is not null)
            {
                return ToEmergencyLocation(fresh, isLastKnown: false);
            }

            var lastKnown = providers
                .Select(provider => GetLastKnown(manager, provider))
                .OfType<AndroidLocation>()
                .MaxBy(location => location.Time);
            return lastKnown is null ? null : ToEmergencyLocation(lastKnown, isLastKnown: true);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Position for the help request unavailable");
            return null;
        }
    }

    /// <summary>Gets the available providers, the most capable first.</summary>
    private static List<string> GetProviders(LocationManager manager)
    {
        var available = manager.GetProviders(enabledOnly: false);
        var preferred = new List<string>();
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
        {
            preferred.Add(LocationManager.FusedProvider);
        }

        preferred.Add(LocationManager.GpsProvider);
        preferred.Add(LocationManager.NetworkProvider);
        return preferred.Where(available.Contains).ToList();
    }

    private AndroidLocation? GetLastKnown(LocationManager manager, string provider)
    {
        try
        {
            return manager.GetLastKnownLocation(provider);
        }
        catch (Exception ex) when (ex is Java.Lang.SecurityException or Java.Lang.IllegalArgumentException)
        {
            // GPS needs precise location; with approximate location only the network provider answers.
            _logger.LogDebug(ex, "No last known position from {Provider}", provider);
            return null;
        }
    }

    private async Task<AndroidLocation?> GetFreshLocationAsync(
        LocationManager manager, IReadOnlyList<string> providers, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var provider = providers.FirstOrDefault(manager.IsProviderEnabled);
        if (provider is null || timeout <= TimeSpan.Zero)
        {
            return null;
        }

        using var signal = new CancellationSignal();
        var result = new TaskCompletionSource<AndroidLocation?>(TaskCreationOptions.RunContinuationsAsynchronously);
        try
        {
            manager.GetCurrentLocation(provider, signal, AndroidApplication.Context.MainExecutor!, new LocationConsumer(result));
        }
        catch (Exception ex) when (ex is Java.Lang.SecurityException or Java.Lang.IllegalArgumentException)
        {
            _logger.LogDebug(ex, "No fresh position from {Provider}", provider);
            return null;
        }

        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(timeout);
        await using (timeoutSource.Token.Register(() => result.TrySetResult(null)))
        {
            var location = await result.Task;
            if (location is null)
            {
                signal.Cancel();
                _logger.LogInformation("No fresh position from {Provider} within {Timeout}", provider, timeout);
            }

            return location;
        }
    }

    private static EmergencyLocation ToEmergencyLocation(AndroidLocation location, bool isLastKnown) => new(
        new GeoCoordinate(location.Latitude, location.Longitude),
        location.HasAccuracy ? location.Accuracy : null,
        DateTimeOffset.FromUnixTimeMilliseconds(location.Time),
        isLastKnown);

    /// <summary>Completes the pending lookup with the position passed by <see cref="LocationManager.GetCurrentLocation(string, CancellationSignal?, Java.Util.Concurrent.IExecutor, IConsumer)"/>.</summary>
    private sealed class LocationConsumer : Java.Lang.Object, IConsumer
    {
        private readonly TaskCompletionSource<AndroidLocation?> _result;

        public LocationConsumer(TaskCompletionSource<AndroidLocation?> result)
        {
            _result = result;
        }

        public void Accept(Java.Lang.Object? value) => _result.TrySetResult(value as AndroidLocation);
    }
}
