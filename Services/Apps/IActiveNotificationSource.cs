namespace Erinnerfant.Services.Apps;

/// <summary>
/// The notifications other apps show right now (issues #65, #116), read live by Android's notification listener once the
/// admin granted the notification access. Nothing is stored; every member is safe to call and never throws.
/// </summary>
public interface IActiveNotificationSource
{
    /// <summary>Gets a value indicating whether the platform can read the notifications of other apps at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the notification access is granted in the system settings.</summary>
    bool HasAccess { get; }

    /// <summary>Gets a value indicating whether the listener is connected, so <see cref="Notifications"/> is the live state.</summary>
    bool IsConnected { get; }

    /// <summary>Gets the notifications shown right now; empty while the listener is not connected.</summary>
    IReadOnlyList<ActiveNotification> Notifications { get; }

    /// <summary>Raised on any thread after <see cref="Notifications"/> or <see cref="IsConnected"/> changed.</summary>
    event EventHandler? Changed;

    /// <summary>Opens the system setting where the notification access of Erinnerfant is granted.</summary>
    void OpenAccessSettings();
}
