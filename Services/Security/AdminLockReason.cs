namespace Erinnerfant.Services.Security;

/// <summary>
/// Why the admin tier was locked again.
/// </summary>
public enum AdminLockReason
{
    /// <summary>The caregiver ended the admin mode.</summary>
    Exited,

    /// <summary>The app went to the background or the screen was turned off.</summary>
    AppBackgrounded,

    /// <summary>Nobody touched the app for <see cref="AdminSessionService.InactivityTimeout"/>.</summary>
    Inactive
}
