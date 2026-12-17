namespace Erinnerfant.Services.Calls;

/// <summary><see cref="IDeviceDialerLauncher"/> for platforms without a phone app to open.</summary>
public sealed class UnsupportedDeviceDialerLauncher : IDeviceDialerLauncher
{
    /// <inheritdoc />
    public Task<bool> OpenDialerAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> OpenCallHistoryAsync() => Task.FromResult(false);
}
