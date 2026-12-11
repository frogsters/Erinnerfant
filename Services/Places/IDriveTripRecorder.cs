using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Records raw trips (<see cref="DriveTrip"/>) as detected by <see cref="TripDetector"/>. Trips in the
/// senior's vehicle count as visits of the vehicle place. Raw trips are not evaluated.
/// </summary>
public interface IDriveTripRecorder
{
    /// <summary>Gets the running trip, or <c>null</c>.</summary>
    Guid? CurrentTripId { get; }

    /// <summary>Starts, confirms or ends the trip for the latest motion and Bluetooth state.</summary>
    /// <returns>What changed.</returns>
    Task<TripAction> UpdateAsync(MotionState motion, bool vehicleConnected, DateTime nowUtc);

    /// <summary>
    /// Ends the running trip and any trip left open by an earlier run of the app, at its last position.
    /// </summary>
    Task CloseOpenTripsAsync(DateTime nowUtc);
}
