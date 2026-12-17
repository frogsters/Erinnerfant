namespace Erinnerfant.Services.Kiosk;

/// <summary>
/// Optional kiosk mode for a dedicated senior phone (issue #30): pins the app to the screen on start and keeps the
/// optional home launcher entry in line with the settings. Every member is safe to call and never throws.
/// </summary>
public interface IKioskService
{
    /// <summary>Gets a value indicating whether the device supports the kiosk mode.</summary>
    bool IsSupported { get; }

    /// <summary>Gets the current lock task state.</summary>
    KioskLockState LockState { get; }

    /// <summary>Gets a value indicating whether the app is pinned or locked to the screen right now.</summary>
    bool IsActive { get; }

    /// <summary>Gets a value indicating whether the app is the default home app of the device.</summary>
    bool IsDefaultHomeApp { get; }

    /// <summary>
    /// Called whenever the main activity resumes: aligns the home launcher entry with the settings once, and pins the
    /// app if a start is pending. A start is pending once per app session if the setting is on, and again after
    /// <see cref="PrepareForExternalApp"/>; a declined or ended pinning is not asked for again in the same session.
    /// </summary>
    void OnAppResumed();

    /// <summary>
    /// Pins the app on the next resume, e.g. when the user comes back from the system settings after the setup assistant
    /// (issue #117).
    /// </summary>
    void RequestStartOnNextResume();

    /// <summary>Pins the app to the screen now; Android asks the user to confirm.</summary>
    /// <returns><c>true</c> if the request reached the system.</returns>
    bool TryStart();

    /// <summary>Ends the pinning now and does not pin again in this session.</summary>
    /// <returns><c>true</c> if the app is no longer pinned.</returns>
    bool TryStop();

    /// <summary>
    /// Ends the pinning before another app opens (phone call, navigation, system settings), because Android does not
    /// start other apps while one is pinned; the pinning is offered again when the app returns.
    /// </summary>
    void PrepareForExternalApp();

    /// <summary>Opens the system settings for choosing the default home app.</summary>
    /// <returns><c>true</c> if the settings were opened.</returns>
    bool TryOpenHomeSettings();
}
