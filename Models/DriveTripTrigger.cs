namespace Erinnerfant.Models;

/// <summary>What detected that a <see cref="DriveTrip"/> started.</summary>
/// <remarks>Stored as an integer: new members are appended only.</remarks>
public enum DriveTripTrigger
{
    /// <summary>The paired Bluetooth device of the vehicle connected.</summary>
    Bluetooth = 0,

    /// <summary>Sustained speed on a straight route, without a Bluetooth connection.</summary>
    Motion = 1
}
