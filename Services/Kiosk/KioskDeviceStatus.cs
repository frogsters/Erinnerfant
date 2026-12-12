namespace Erinnerfant.Services.Kiosk;

/// <summary>Device state read by an <see cref="IKioskStatusProvider"/>.</summary>
/// <param name="Network">Current connection.</param>
/// <param name="BatteryPercent">Battery level from 0 to 100, or <c>null</c> if unknown.</param>
/// <param name="IsCharging">Whether the battery is charging.</param>
/// <param name="Ringer">Current ringer mode.</param>
public sealed record KioskDeviceStatus(KioskNetworkKind Network, int? BatteryPercent, bool IsCharging, KioskRingerMode Ringer)
{
    /// <summary>Gets the state shown when the device cannot be read.</summary>
    public static KioskDeviceStatus Unknown { get; } = new(KioskNetworkKind.Offline, null, false, KioskRingerMode.Normal);
}
