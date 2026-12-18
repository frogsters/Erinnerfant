namespace Erinnerfant.Services.Security;

/// <summary>
/// Remembers that Erinnerfant itself opened an Android system screen, such as a permission dialog, a role request or a
/// system settings page. While this is pending, the app going to the background does not lock the caregiver area, so the
/// user comes back to the page they started from (issue #150).
/// </summary>
public interface IExternalSystemUiGuard
{
    /// <summary>Gets a value indicating whether a system screen opened by the app may still be shown.</summary>
    bool IsPending { get; }

    /// <summary>Marks that the app is about to open a system screen. Call it right before the screen is requested.</summary>
    void Begin();

    /// <summary>Forgets the pending system screen, e.g. when the app is in the foreground again or the screen did not open.</summary>
    void End();
}
