namespace Erinnerfant.Models.PermissionOverview;

/// <summary>Live grant state of one permission or system role (issue #124).</summary>
public enum AppPermissionGrantState
{
    /// <summary>Granted.</summary>
    Granted,

    /// <summary>Not granted.</summary>
    Denied,

    /// <summary>Only partly granted, e.g. approximate instead of precise location.</summary>
    PartiallyGranted,

    /// <summary>Granted automatically on this Android version, so nothing has to be done.</summary>
    NotRequiredOnThisVersion,

    /// <summary>Not available on this platform or device.</summary>
    Unsupported,
}
