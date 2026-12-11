using System.Runtime.Versioning;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.Locations;
using Android.OS;
using AndroidX.Core.App;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;
using AndroidLocation = Android.Locations.Location;

namespace Erinnerfant.Platforms.Android.Services.Places;

/// <summary>
/// Foreground service of type location: requests positions as told by
/// <see cref="AndroidLocationTrackingPlatformService"/> and shows the permanent tracking notification.
/// After the system restarted it (sticky), it asks <see cref="IPlaceTrackingService"/> to take over again.
/// </summary>
[Service(
    Name = "at.erinnerfant.app.LocationTrackingForegroundService",
    Exported = false,
    ForegroundServiceType = ForegroundService.TypeLocation)]
public sealed class LocationTrackingForegroundService : Service, ILocationListener
{
    private const string ActionApply = "at.erinnerfant.app.action.APPLY_TRACKING";
    private const string IntervalExtra = "intervalMs";
    private const string DistanceExtra = "distanceMeters";
    private const string AccuracyExtra = "accuracy";
    private const string ChannelId = "place_tracking";
    private const int NotificationId = 4711;

    private static volatile bool s_isRunning;

    private LocationManager? _locationManager;
    private ILogger? _logger;

    /// <summary>Gets a value indicating whether the service is running in this process.</summary>
    public static bool IsRunning => s_isRunning;

    /// <summary>Creates the intent that starts the service or changes its requests.</summary>
    public static Intent CreateApplyIntent(Context context, TrackingInterval interval) =>
        new Intent(context, typeof(LocationTrackingForegroundService))
            .SetAction(ActionApply)!
            .PutExtra(IntervalExtra, (long)interval.Interval.TotalMilliseconds)!
            .PutExtra(DistanceExtra, (float)interval.MinimumDistanceMeters)!
            .PutExtra(AccuracyExtra, (int)interval.Accuracy);

    /// <inheritdoc />
    public override IBinder? OnBind(Intent? intent) => null;

    /// <inheritdoc />
    public override void OnCreate()
    {
        base.OnCreate();
        _logger = IPlatformApplication.Current?.Services.GetService<ILogger<LocationTrackingForegroundService>>();
        _locationManager = GetSystemService(LocationService) as LocationManager;
    }

    /// <inheritdoc />
    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        try
        {
            StartForeground(NotificationId, BuildNotification(), ForegroundService.TypeLocation);
        }
        catch (Exception ex)
        {
            // E.g. the system no longer allows starting from the background; the next app start resumes.
            _logger?.LogError(ex, "Location tracking could not enter the foreground");
            StopSelf();
            return StartCommandResult.NotSticky;
        }

        s_isRunning = true;
        if (intent?.Action == ActionApply)
        {
            RequestUpdates(ReadInterval(intent));
        }
        else
        {
            RequestUpdates(AdaptiveTrackingPolicy.Moving);
            _ = ResumeAfterRestartAsync();
        }

        return StartCommandResult.Sticky;
    }

    /// <inheritdoc />
    public override void OnDestroy()
    {
        s_isRunning = false;
        _locationManager?.RemoveUpdates(this);
        StopForeground(StopForegroundFlags.Remove);
        base.OnDestroy();
    }

    /// <inheritdoc />
    public void OnLocationChanged(AndroidLocation location)
    {
        var sample = new LocationSample
        {
            Id = Guid.NewGuid(),
            TimestampUtc = DateTime.UnixEpoch.AddMilliseconds(location.Time),
            Latitude = location.Latitude,
            Longitude = location.Longitude,
            AccuracyMeters = location.HasAccuracy ? location.Accuracy : null,
            SpeedMetersPerSecond = location.HasSpeed ? location.Speed : null
        };
        if (IPlatformApplication.Current?.Services.GetService<ILocationTrackingPlatformService>() is AndroidLocationTrackingPlatformService platform)
        {
            platform.Publish(sample);
        }
    }

    /// <inheritdoc />
    public void OnProviderEnabled(string provider)
    {
        // Positions resume by themselves.
    }

    /// <inheritdoc />
    public void OnProviderDisabled(string provider)
    {
        // Positions resume by themselves once the provider is switched on again.
    }

    /// <inheritdoc />
    public void OnStatusChanged(string? provider, Availability status, Bundle? extras)
    {
        // Not called on Android 10 and later.
    }

    private static TrackingInterval ReadInterval(Intent intent) => new(
        TimeSpan.FromMilliseconds(intent.GetLongExtra(IntervalExtra, (long)AdaptiveTrackingPolicy.Moving.Interval.TotalMilliseconds)),
        intent.GetFloatExtra(DistanceExtra, (float)AdaptiveTrackingPolicy.Moving.MinimumDistanceMeters),
        (TrackingAccuracy)intent.GetIntExtra(AccuracyExtra, (int)AdaptiveTrackingPolicy.Moving.Accuracy));

    private void RequestUpdates(TrackingInterval interval)
    {
        if (_locationManager is null)
        {
            return;
        }

        try
        {
            _locationManager.RemoveUpdates(this);
            var provider = SelectProvider(_locationManager, interval.Accuracy);
            if (provider is null)
            {
                _logger?.LogWarning("No location provider available");
                return;
            }

            var intervalMs = (long)interval.Interval.TotalMilliseconds;
            var distance = (float)interval.MinimumDistanceMeters;
            if (OperatingSystem.IsAndroidVersionAtLeast(31))
            {
                var request = new LocationRequest.Builder(intervalMs)
                    .SetMinUpdateDistanceMeters(distance)
                    .SetQuality((int)ToQuality(interval.Accuracy))
                    .Build();
                _locationManager.RequestLocationUpdates(provider, request, MainExecutor!, this);
            }
            else
            {
                _locationManager.RequestLocationUpdates(provider, intervalMs, distance, this, Looper.MainLooper);
            }

            _logger?.LogInformation("Requesting positions from {Provider} every {Interval}", provider, interval.Interval);
        }
        catch (Java.Lang.SecurityException ex)
        {
            _logger?.LogError(ex, "Location permission missing for the tracking");
        }
    }

    private static string? SelectProvider(LocationManager manager, TrackingAccuracy accuracy)
    {
        var fused = OperatingSystem.IsAndroidVersionAtLeast(31) && manager.HasProvider(LocationManager.FusedProvider)
            ? LocationManager.FusedProvider
            : null;
        string?[] preferred = accuracy switch
        {
            TrackingAccuracy.High => [LocationManager.GpsProvider, fused, LocationManager.NetworkProvider],
            TrackingAccuracy.Balanced => [fused, LocationManager.NetworkProvider, LocationManager.GpsProvider],
            _ => [LocationManager.NetworkProvider, fused, LocationManager.PassiveProvider]
        };
        return preferred.FirstOrDefault(p => p is not null && manager.IsProviderEnabled(p));
    }

    [SupportedOSPlatform("android31.0")]
    private static LocationRequestQuality ToQuality(TrackingAccuracy accuracy) => accuracy switch
    {
        TrackingAccuracy.High => LocationRequestQuality.HighAccuracy,
        TrackingAccuracy.Balanced => LocationRequestQuality.BalancedPowerAccuracy,
        _ => LocationRequestQuality.LowPower
    };

    private async Task ResumeAfterRestartAsync()
    {
        try
        {
            var tracking = IPlatformApplication.Current?.Services.GetService<IPlaceTrackingService>();
            if (tracking is not null)
            {
                await tracking.SyncTrackingAsync().ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Resuming the location tracking failed");
        }
    }

    private Notification BuildNotification()
    {
        var manager = NotificationManagerCompat.From(this)!;
        manager.CreateNotificationChannel(new NotificationChannel(ChannelId, AppResources.PlaceTrackingChannelName, NotificationImportance.Low)
        {
            Description = AppResources.PlaceTrackingChannelDescription
        });

        var openApp = PendingIntent.GetActivity(
            this,
            NotificationId,
            new Intent(this, typeof(MainActivity)).AddFlags(ActivityFlags.NewTask | ActivityFlags.SingleTop),
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        return new NotificationCompat.Builder(this, ChannelId)
            .SetSmallIcon(Resource.Drawable.ic_stat_place)!
            .SetContentTitle(AppResources.PlaceTrackingNotificationTitle)!
            .SetContentText(AppResources.PlaceTrackingNotificationText)!
            .SetOngoing(true)!
            .SetCategory(NotificationCompat.CategoryService)!
            .SetPriority(NotificationCompat.PriorityLow)!
            .SetForegroundServiceBehavior(NotificationCompat.ForegroundServiceImmediate)!
            .SetContentIntent(openApp)!
            .Build()!;
    }
}
