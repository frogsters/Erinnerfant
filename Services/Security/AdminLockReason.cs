namespace Erinnerfant.Services.Security;

/// <summary>
/// Why the admin tier was locked again.
/// </summary>
public enum AdminLockReason
{
    /// <summary>The caregiver ended the admin mode.</summary>
    Exited,

    /// <summary>The app went to the background.</summary>
    AppBackgrounded
}
