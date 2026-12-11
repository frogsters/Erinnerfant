using Erinnerfant.Services.Calls;

namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Calls the first emergency contact after a help request; as a general <see cref="IPhoneCallLauncher"/> it also
/// places the calls of the proactive contact cards.
/// </summary>
public interface IEmergencyDialer : IPhoneCallLauncher
{
    /// <summary>
    /// Asks for the permission to place calls directly, while the admin switches the automatic call on.
    /// Never throws.
    /// </summary>
    /// <returns><c>true</c> if calls are placed without a further tap; otherwise the dialer opens with the number.</returns>
    Task<bool> RequestCallPermissionAsync();
}
