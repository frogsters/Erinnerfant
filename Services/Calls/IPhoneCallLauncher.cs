namespace Erinnerfant.Services.Calls;

/// <summary>
/// Starts a phone call, e.g. from a proactive contact card.
/// </summary>
public interface IPhoneCallLauncher
{
    /// <summary>
    /// Calls <paramref name="phoneNumber"/> directly where the call permission was granted, or opens the dialer with
    /// it otherwise. Never throws.
    /// </summary>
    /// <returns><c>true</c> if the call or the dialer was started.</returns>
    Task<bool> CallAsync(string phoneNumber);
}
