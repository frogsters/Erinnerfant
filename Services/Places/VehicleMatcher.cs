using Erinnerfant.Models;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Assigns trips to one of the household's vehicles, which are <see cref="Place"/>s of the source
/// <see cref="PlaceSource.Vehicle"/>.
/// </summary>
public static class VehicleMatcher
{
    /// <summary>Gets a value indicating whether two Bluetooth addresses denote the same device.</summary>
    public static bool IsSameDevice(string? first, string? second) =>
        !string.IsNullOrEmpty(first) && string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

    /// <summary>Finds the vehicle whose Bluetooth device has <paramref name="deviceAddress"/>, or <c>null</c>.</summary>
    /// <param name="vehicles">The configured vehicles.</param>
    /// <param name="deviceAddress">MAC address of the connected device.</param>
    public static Place? FindByDevice(IEnumerable<Place> vehicles, string? deviceAddress)
    {
        ArgumentNullException.ThrowIfNull(vehicles);
        return vehicles.FirstOrDefault(v => IsSameDevice(v.BluetoothDeviceAddress, deviceAddress));
    }

    /// <summary>
    /// Finds the vehicle a trip detected by motion belongs to: the only vehicle without a Bluetooth device.
    /// The result is <c>null</c> when there is none or when several vehicles without a device make it ambiguous.
    /// </summary>
    /// <param name="vehicles">The configured vehicles.</param>
    public static Place? FindForMotionTrip(IEnumerable<Place> vehicles)
    {
        ArgumentNullException.ThrowIfNull(vehicles);
        var withoutDevice = vehicles.Where(v => string.IsNullOrEmpty(v.BluetoothDeviceAddress)).Take(2).ToList();
        return withoutDevice.Count == 1 ? withoutDevice[0] : null;
    }
}
