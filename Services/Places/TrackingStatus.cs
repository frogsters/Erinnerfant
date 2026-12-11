namespace Erinnerfant.Services.Places;

/// <summary>Why the location tracking is or is not running.</summary>
public enum TrackingState
{
    /// <summary>Switched off by the admin, or the places feature is disabled.</summary>
    Off,

    /// <summary>The platform offers no background location tracking (e.g. iOS for now).</summary>
    Unsupported,

    /// <summary>Switched on, but the location access "Immer zulassen" is missing.</summary>
    PermissionMissing,

    /// <summary>Running.</summary>
    Active
}

/// <summary>Current state of the location tracking, shown by the tracking indicator.</summary>
/// <param name="State">Whether the tracking runs.</param>
/// <param name="Mode">The power mode while running; <see cref="TrackingMode.Off"/> otherwise.</param>
public sealed record TrackingStatus(TrackingState State, TrackingMode Mode)
{
    /// <summary>Gets the status before the tracking was synchronized.</summary>
    public static TrackingStatus Off { get; } = new(TrackingState.Off, TrackingMode.Off);

    /// <summary>Gets a value indicating whether positions are being recorded.</summary>
    public bool IsActive => State == TrackingState.Active;

    /// <summary>Gets the current location requests, or <c>null</c> while not running.</summary>
    public TrackingInterval? Interval => IsActive ? AdaptiveTrackingPolicy.GetInterval(Mode) : null;
}
