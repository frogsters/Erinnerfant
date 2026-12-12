namespace Erinnerfant.Services.Kiosk;

/// <summary>Everything the kiosk status bar shows at one minute (issue #50).</summary>
/// <param name="LocalTime">Local time, cut to the minute.</param>
/// <param name="Network">Current connection.</param>
/// <param name="BatteryPercent">Battery level from 0 to 100, or <c>null</c> if unknown.</param>
/// <param name="IsCharging">Whether the battery is charging.</param>
/// <param name="Ringer">Current ringer mode.</param>
public sealed record KioskStatusSnapshot(
    DateTime LocalTime,
    KioskNetworkKind Network,
    int? BatteryPercent,
    bool IsCharging,
    KioskRingerMode Ringer)
{
    /// <summary>Battery level below which the bar warns while the phone is not charging.</summary>
    public const int LowBatteryThreshold = 20;

    /// <summary>Gets a value indicating whether the battery is low and not charging.</summary>
    public bool IsBatteryLow => !IsCharging && BatteryPercent is < LowBatteryThreshold;

    /// <summary>Gets a value indicating whether the phone does not ring (silent or vibrate).</summary>
    public bool IsMuted => Ringer != KioskRingerMode.Normal;

    /// <summary>Creates a snapshot from the local time and the device state.</summary>
    public static KioskStatusSnapshot Create(DateTime localTime, KioskDeviceStatus device)
    {
        ArgumentNullException.ThrowIfNull(device);
        var minute = new DateTime(localTime.Year, localTime.Month, localTime.Day, localTime.Hour, localTime.Minute, 0, localTime.Kind);
        int? battery = device.BatteryPercent is { } percent ? Math.Clamp(percent, 0, 100) : null;
        return new KioskStatusSnapshot(minute, device.Network, battery, device.IsCharging, device.Ringer);
    }
}
