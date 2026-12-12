namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Sends the location text message of a help request to the first emergency contact, in parallel to the call
/// (issues #33 and #51).
/// </summary>
public interface IEmergencySmsSender
{
    /// <summary>Gets a value indicating whether the device can send text messages at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the app may send text messages without asking.</summary>
    bool HasPermission { get; }

    /// <summary>Asks for the permission to send text messages.</summary>
    /// <returns><c>true</c> if granted.</returns>
    Task<bool> RequestPermissionAsync();

    /// <summary>
    /// Sends <paramref name="text"/> to <paramref name="phoneNumber"/> and waits for the confirmation of the mobile
    /// network until <paramref name="cancellationToken"/> is cancelled. Never throws for send failures.
    /// </summary>
    /// <returns>The outcome; <see cref="EmergencySmsSendStatus.HandedToSystem"/> if no confirmation arrived in time.</returns>
    Task<EmergencySmsSendResult> SendAsync(string phoneNumber, string text, CancellationToken cancellationToken = default);
}
