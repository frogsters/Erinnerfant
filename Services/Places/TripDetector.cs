using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>State of the trip detection between two evaluations.</summary>
/// <param name="ActiveTrigger">What started the running trip, or <c>null</c> if none is running.</param>
/// <param name="LastDrivingUtc">When driving was last seen during a trip started by motion.</param>
public sealed record TripState(DriveTripTrigger? ActiveTrigger, DateTime? LastDrivingUtc)
{
    /// <summary>Gets the state without a running trip.</summary>
    public static TripState Idle { get; } = new(null, null);

    /// <summary>Gets a value indicating whether a trip is running.</summary>
    public bool IsInTrip => ActiveTrigger is not null;
}

/// <summary>What a <see cref="TripTransition"/> asks the caller to do.</summary>
public enum TripAction
{
    /// <summary>Nothing changes.</summary>
    None,

    /// <summary>A new trip starts.</summary>
    Start,

    /// <summary>A trip started by motion turns out to be in the vehicle: its Bluetooth connected.</summary>
    ConfirmVehicle,

    /// <summary>The running trip ends.</summary>
    End
}

/// <summary>Result of <see cref="TripDetector.Evaluate"/>.</summary>
/// <param name="Action">What to do.</param>
/// <param name="State">The new state.</param>
/// <param name="AtUtc">When the trip started or ended.</param>
public sealed record TripTransition(TripAction Action, TripState State, DateTime AtUtc);

/// <summary>
/// Decides when trips start and end. The connected Bluetooth device of the vehicle is the reliable
/// trigger; without it, driving according to <see cref="MotionClassifier"/> starts a trip, which ends
/// after <see cref="DrivingDetectionOptions.TripEndDelay"/> without driving.
/// </summary>
public static class TripDetector
{
    /// <summary>Evaluates the next input.</summary>
    /// <param name="state">The current state.</param>
    /// <param name="motion">The latest motion.</param>
    /// <param name="vehicleConnected">Whether the vehicle's Bluetooth device is connected.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="options">Thresholds.</param>
    public static TripTransition Evaluate(TripState state, MotionState motion, bool vehicleConnected, DateTime nowUtc, DrivingDetectionOptions options)
    {
        ArgumentNullException.ThrowIfNull(state);
        ArgumentNullException.ThrowIfNull(options);

        switch (state.ActiveTrigger)
        {
            case null when vehicleConnected:
                return new TripTransition(TripAction.Start, new TripState(DriveTripTrigger.Bluetooth, null), nowUtc);
            case null when motion == MotionState.Driving:
                return new TripTransition(TripAction.Start, new TripState(DriveTripTrigger.Motion, nowUtc), nowUtc);
            case null:
                return new TripTransition(TripAction.None, state, nowUtc);
            case DriveTripTrigger.Bluetooth when !vehicleConnected:
                return new TripTransition(TripAction.End, TripState.Idle, nowUtc);
            case DriveTripTrigger.Bluetooth:
                return new TripTransition(TripAction.None, state, nowUtc);
            case DriveTripTrigger.Motion when vehicleConnected:
                return new TripTransition(TripAction.ConfirmVehicle, new TripState(DriveTripTrigger.Bluetooth, null), nowUtc);
            case DriveTripTrigger.Motion when motion == MotionState.Driving:
                return new TripTransition(TripAction.None, state with { LastDrivingUtc = nowUtc }, nowUtc);
            default:
                var lastDriving = state.LastDrivingUtc ?? nowUtc;
                return nowUtc - lastDriving >= options.TripEndDelay
                    ? new TripTransition(TripAction.End, TripState.Idle, lastDriving)
                    : new TripTransition(TripAction.None, state, nowUtc);
        }
    }
}
