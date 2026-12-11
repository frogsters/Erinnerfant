namespace Erinnerfant.Services.Accessibility;

/// <summary>
/// Reads the system accessibility preferences (font scale, high contrast) and reports changes.
/// </summary>
public interface ISystemAccessibilityService
{
    /// <summary>Gets the most recently read state.</summary>
    SystemAccessibilityState Current { get; }

    /// <summary>Raised on the UI thread after <see cref="Refresh"/> found a different state.</summary>
    event EventHandler<SystemAccessibilityState>? Changed;

    /// <summary>
    /// Reads the system preferences again, e.g. when the app returns to the foreground or the configuration changed.
    /// </summary>
    void Refresh();
}
