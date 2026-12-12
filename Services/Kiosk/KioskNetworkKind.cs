namespace Erinnerfant.Services.Kiosk;

/// <summary>Connection the kiosk status bar shows (issue #50).</summary>
public enum KioskNetworkKind
{
    /// <summary>No usable network.</summary>
    Offline,

    /// <summary>Connected through Wi-Fi.</summary>
    Wifi,

    /// <summary>Connected through the mobile network.</summary>
    Cellular,

    /// <summary>Connected through another transport such as Ethernet.</summary>
    Other
}
