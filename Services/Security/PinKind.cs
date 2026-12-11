namespace Erinnerfant.Services.Security;

/// <summary>
/// The two separately stored PINs of the two-tier security concept.
/// </summary>
public enum PinKind
{
    /// <summary>Optional PIN of the senior; unlocks the user tier and is the fallback for biometrics.</summary>
    User,

    /// <summary>PIN of the caregiver; the only way to unlock the admin tier.</summary>
    Admin
}
