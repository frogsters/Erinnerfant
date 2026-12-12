namespace Erinnerfant.Services.Emergency;

/// <summary><see cref="IEmergencySmsSender"/> for platforms without text messages; the call goes ahead without one.</summary>
public sealed class UnsupportedEmergencySmsSender : IEmergencySmsSender
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool HasPermission => false;

    /// <inheritdoc />
    public Task<bool> RequestPermissionAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public Task<EmergencySmsSendResult> SendAsync(string phoneNumber, string text, CancellationToken cancellationToken = default) =>
        Task.FromResult(new EmergencySmsSendResult(EmergencySmsSendStatus.Unsupported));
}
