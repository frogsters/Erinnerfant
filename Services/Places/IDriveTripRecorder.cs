using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Records raw trips (<see cref="DriveTrip"/>) as detected by <see cref="TripDetector"/>. Trips in the
/// senior's vehicles count as visits of the matched vehicle place. Raw trips are not evaluated.
/// </summary>
public interface IDriveTripRecorder
{
    /// <summary>Gets the running trip, or <c>null</c>.</summary>
    Guid? CurrentTripId { get; }

    /// <summary>Starts, confirms or ends the trip for the latest motion and Bluetooth state.</summary>
    /// <param name="motion">The latest motion.</param>
    /// <param name="connectedDeviceAddress">
    /// The MAC address of the vehicle device that is connected, or <c>null</c> while none is; if several
    /// are connected, the one that connected last.
    /// </param>
    /// <param name="nowUtc">The current time.</param>
    /// <returns>What changed.</returns>
    Task<TripAction> UpdateAsync(MotionState motion, string? connectedDeviceAddress, DateTime nowUtc);

    /// <summary>
    /// Ends the running trip and any trip left open by an earlier run of the app, at its last position.
    /// </summary>
    Task CloseOpenTripsAsync(DateTime nowUtc);
}
