namespace Erinnerfant.Services.Places;

/// <summary>Location access granted by the user.</summary>
public enum LocationPermissionState
{
    /// <summary>No location access.</summary>
    Denied,

    /// <summary>Only while the app is in use; not enough for the background tracking.</summary>
    WhileInUse,

    /// <summary>"Immer zulassen" (Android 10+ background location).</summary>
    Always
}
