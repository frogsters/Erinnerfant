using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// The platform's background location tracking (on Android a foreground service of type location).
/// </summary>
public interface ILocationTrackingPlatformService
{
    /// <summary>Gets a value indicating whether the platform supports background location tracking.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the tracking is running, also after a restart by the system.</summary>
    bool IsRunning { get; }

    /// <summary>Raised for every new position; may be raised on any thread.</summary>
    event EventHandler<LocationSample>? SampleReceived;

    /// <summary>Starts the tracking with the given requests; idempotent.</summary>
    Task StartAsync(TrackingInterval interval);

    /// <summary>Changes the requests of the running tracking.</summary>
    Task UpdateAsync(TrackingInterval interval);

    /// <summary>Stops the tracking; idempotent.</summary>
    Task StopAsync();
}
