namespace Erinnerfant.Services.Kiosk;

/// <summary>Whether Android currently keeps the app pinned to the screen (issue #30).</summary>
public enum KioskLockState
{
    /// <summary>The app can be left as usual.</summary>
    Inactive,

    /// <summary>Screen pinning ("App anheften") confirmed by the user; leaving needs the unpin gesture.</summary>
    Pinned,

    /// <summary>Lock task mode allowed by a device policy; the app cannot be left at all.</summary>
    Locked
}
