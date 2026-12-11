using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// <see cref="ILocationTrackingPlatformService"/> for platforms without background location tracking; tracks nothing.
/// </summary>
public sealed class UnsupportedLocationTrackingPlatformService : ILocationTrackingPlatformService
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsRunning => false;

    /// <inheritdoc />
    public event EventHandler<LocationSample>? SampleReceived
    {
        add { }
        remove { }
    }

    /// <inheritdoc />
    public Task StartAsync(TrackingInterval interval) => Task.CompletedTask;

    /// <inheritdoc />
    public Task UpdateAsync(TrackingInterval interval) => Task.CompletedTask;

    /// <inheritdoc />
    public Task StopAsync() => Task.CompletedTask;
}
