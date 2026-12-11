using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Runs the background location tracking: the per-installation switch, the platform tracking with
/// adaptive intervals, the vehicle's Bluetooth trigger, raw trips, stay detection and the retention.
/// </summary>
public interface IPlaceTrackingService
{
    /// <summary>Gets the current state for the tracking indicator.</summary>
    TrackingStatus Status { get; }

    /// <summary>Gets a value indicating whether the platform supports background location tracking.</summary>
    bool IsSupported { get; }

    /// <summary>Raised when <see cref="Status"/> changes; may be raised on any thread.</summary>
    event EventHandler<TrackingStatus>? StatusChanged;

    /// <summary>Gets the stored settings.</summary>
    Task<PlaceTrackingSettings> GetSettingsAsync();

    /// <summary>Switches the tracking for this installation on or off and applies it.</summary>
    Task SetTrackingEnabledAsync(bool enabled);

    /// <summary>Stores how long raw trips are kept and purges the trips that are expired now.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="retention"/> is not 12, 24 or 36 months.</exception>
    Task SetRetentionAsync(RawDataRetention retention);

    /// <summary>
    /// Starts or stops the platform tracking and the Bluetooth trigger to match the feature, the switch
    /// and the permissions, purges expired trips and records finished stays. Never throws.
    /// </summary>
    Task SyncTrackingAsync();

    /// <summary>
    /// Records a new raw position: stores it, updates the trip and the power mode and checks for
    /// finished stays when the senior starts moving again. Ignored while the tracking is not active.
    /// </summary>
    Task RecordSampleAsync(LocationSample sample);
}
