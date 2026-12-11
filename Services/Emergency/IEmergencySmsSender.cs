namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Sends the location text message of a help request to the first emergency contact before the call (issue #33).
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

    /// <summary>Sends <paramref name="text"/> to <paramref name="phoneNumber"/>.</summary>
    /// <returns><c>true</c> if the message was handed to the system for sending.</returns>
    Task<bool> SendAsync(string phoneNumber, string text, CancellationToken cancellationToken = default);
}
