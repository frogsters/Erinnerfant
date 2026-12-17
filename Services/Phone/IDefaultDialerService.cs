namespace Erinnerfant.Services.Phone;

/// <summary>
/// The default phone app role of the device (<c>ROLE_DIALER</c>, issue #97). Only the default phone app gets incoming and
/// outgoing calls into its own call screen, so the phone function stays inside Erinnerfant in the kiosk mode. The role
/// always applies to the whole device, not only to the kiosk mode.
/// </summary>
public interface IDefaultDialerService
{
    /// <summary>Gets a value indicating whether the device offers the role at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether Erinnerfant is the default phone app right now.</summary>
    bool IsDefaultDialer { get; }

    /// <summary>Shows the system dialog making Erinnerfant the default phone app. Never throws.</summary>
    /// <returns><c>true</c> if Erinnerfant holds the role afterwards.</returns>
    Task<bool> RequestDefaultDialerAsync();

    /// <summary>
    /// Opens the system settings of the default apps, where another phone app can be chosen again. A pinned kiosk mode is
    /// paused first. Never throws.
    /// </summary>
    /// <returns><c>true</c> if the settings were opened.</returns>
    Task<bool> OpenDefaultAppsSettingsAsync();
}

/// <summary><see cref="IDefaultDialerService"/> of platforms without a default phone app role, e.g. iOS.</summary>
public sealed class UnsupportedDefaultDialerService : IDefaultDialerService
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool IsDefaultDialer => false;

    /// <inheritdoc />
    public Task<bool> RequestDefaultDialerAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> OpenDefaultAppsSettingsAsync() => Task.FromResult(false);
}
