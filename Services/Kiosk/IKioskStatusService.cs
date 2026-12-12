namespace Erinnerfant.Services.Kiosk;

/// <summary>
/// State of the own status bar shown at the very top while the kiosk mode is active (issue #50), because Android
/// hides the system status icons while the app is pinned. Every member is safe to call and never throws.
/// </summary>
public interface IKioskStatusService
{
    /// <summary>Raised, possibly on a background thread, when <see cref="Current"/> changed.</summary>
    event EventHandler? Changed;

    /// <summary>Gets a value indicating whether the bar is shown, i.e. the kiosk mode is active.</summary>
    bool IsVisible { get; }

    /// <summary>Gets the shown texts and glyphs, or <c>null</c> while the bar is hidden.</summary>
    KioskStatusPresentation? Current { get; }

    /// <summary>Starts the periodic updates and the device monitoring; called when the app enters the foreground.</summary>
    void Start();

    /// <summary>Stops the updates; called when the app leaves the foreground.</summary>
    void Stop();

    /// <summary>Reads the kiosk and device state now, e.g. after the pinning was confirmed.</summary>
    void Refresh();
}
