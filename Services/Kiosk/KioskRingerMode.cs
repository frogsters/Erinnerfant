namespace Erinnerfant.Services.Kiosk;

/// <summary>Ringer mode of the device as the kiosk status bar shows it (issue #50).</summary>
public enum KioskRingerMode
{
    /// <summary>The phone rings.</summary>
    Normal,

    /// <summary>The phone only vibrates.</summary>
    Vibrate,

    /// <summary>The phone is silent.</summary>
    Silent
}
