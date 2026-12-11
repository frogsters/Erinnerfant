namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Hands help requests to the Erinnerfant push backend, which notifies the devices of the admin contacts.
/// </summary>
public interface IEmergencyPushClient
{
    /// <summary>Gets a value indicating whether a push backend is configured.</summary>
    bool IsConfigured { get; }

    /// <summary>Sends a help request. Never throws, except when <paramref name="cancellationToken"/> is cancelled.</summary>
    Task<EmergencyPushResult> SendAsync(EmergencyPushMessage message, CancellationToken cancellationToken = default);
}
