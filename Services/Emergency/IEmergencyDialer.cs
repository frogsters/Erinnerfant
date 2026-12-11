namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Calls the first emergency contact after a help request.
/// </summary>
public interface IEmergencyDialer
{
    /// <summary>
    /// Asks for the permission to place calls directly, while the admin switches the automatic call on.
    /// Never throws.
    /// </summary>
    /// <returns><c>true</c> if calls are placed without a further tap; otherwise the dialer opens with the number.</returns>
    Task<bool> RequestCallPermissionAsync();

    /// <summary>
    /// Calls <paramref name="phoneNumber"/>, or opens the dialer with it where calls cannot be placed directly.
    /// Never throws.
    /// </summary>
    /// <returns><c>true</c> if the call or the dialer was started.</returns>
    Task<bool> CallAsync(string phoneNumber);
}
