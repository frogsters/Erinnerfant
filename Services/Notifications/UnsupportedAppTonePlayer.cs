namespace Erinnerfant.Services.Notifications;

/// <summary><see cref="IAppTonePlayer"/> for platforms without the start tone.</summary>
public sealed class UnsupportedAppTonePlayer : IAppTonePlayer
{
    /// <inheritdoc />
    public Task<AppTonePlayResult> PlayStartToneAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(AppTonePlayResult.Unsupported);
}
