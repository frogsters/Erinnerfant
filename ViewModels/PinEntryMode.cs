namespace Erinnerfant.ViewModels;

/// <summary>
/// What the PIN entry page is used for.
/// </summary>
public enum PinEntryMode
{
    /// <summary>Unlock the admin tier with the admin PIN; switches to <see cref="CreateAdminPin"/> if none exists.</summary>
    UnlockAdmin,

    /// <summary>Set up the first admin PIN (entered twice) and unlock the admin tier.</summary>
    CreateAdminPin,

    /// <summary>Replace the admin PIN while the admin tier is unlocked.</summary>
    ChangeAdminPin,

    /// <summary>Set or replace the user PIN while the admin tier is unlocked.</summary>
    SetUserPin,

    /// <summary>Unlock the user tier on app start: biometrics if enabled, the user PIN as fallback.</summary>
    UnlockUser
}
