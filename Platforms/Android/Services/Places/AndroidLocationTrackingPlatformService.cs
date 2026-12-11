using Android.Content;
using Android.Locations;
using Erinnerfant.Models;
using Erinnerfant.Services.Places;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Places;

/// <summary>
/// Runs the location tracking in <see cref="LocationTrackingForegroundService"/>, which keeps working while
/// the app is closed and shows the permanent "Ortung" notification.
/// </summary>
public sealed class AndroidLocationTrackingPlatformService : ILocationTrackingPlatformService
{
    private readonly ILogger<AndroidLocationTrackingPlatformService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidLocationTrackingPlatformService"/> class.
    /// </summary>
    public AndroidLocationTrackingPlatformService(ILogger<AndroidLocationTrackingPlatformService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler<LocationSample>? SampleReceived;

    /// <inheritdoc />
    public bool IsSupported => AndroidApplication.Context.GetSystemService(Context.LocationService) is LocationManager;

    /// <inheritdoc />
    public bool IsRunning => LocationTrackingForegroundService.IsRunning;

    /// <inheritdoc />
    public Task StartAsync(TrackingInterval interval)
    {
        var context = AndroidApplication.Context;
        context.StartForegroundService(LocationTrackingForegroundService.CreateApplyIntent(context, interval));
        _logger.LogInformation("Location tracking service started");
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task UpdateAsync(TrackingInterval interval)
    {
        if (!IsRunning)
        {
            return StartAsync(interval);
        }

        var context = AndroidApplication.Context;
        context.StartService(LocationTrackingForegroundService.CreateApplyIntent(context, interval));
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public Task StopAsync()
    {
        var context = AndroidApplication.Context;
        context.StopService(new Intent(context, typeof(LocationTrackingForegroundService)));
        _logger.LogInformation("Location tracking service stopped");
        return Task.CompletedTask;
    }

    /// <summary>Hands a position from the foreground service to the subscribers.</summary>
    internal void Publish(LocationSample sample) => SampleReceived?.Invoke(this, sample);
}
