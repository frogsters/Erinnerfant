namespace Erinnerfant.Services.Calls;

/// <summary>
/// Access needed to detect calls without the device call log (issue #69): the phone state (<c>READ_PHONE_STATE</c>) for every
/// tracked call, and the call screening role (<c>ROLE_CALL_SCREENING</c>) to also know calls made or received outside Erinnerfant.
/// </summary>
public interface ICallDetectionAccess
{
    /// <summary>Gets a value indicating whether the platform can detect calls at all.</summary>
    bool IsSupported { get; }

    /// <summary>Gets a value indicating whether the phone state may be read.</summary>
    bool CanTrackCallState { get; }

    /// <summary>Gets a value indicating whether Erinnerfant holds the call screening role.</summary>
    bool IsCallScreeningRoleHeld { get; }

    /// <summary>Requests the phone state and, where required, notifications. Never throws.</summary>
    /// <returns><c>true</c> if the phone state may be read afterwards.</returns>
    Task<bool> RequestCallStateAccessAsync();

    /// <summary>Shows the system dialog granting the call screening role. Never throws.</summary>
    /// <returns><c>true</c> if the role is held afterwards.</returns>
    Task<bool> RequestCallScreeningRoleAsync();
}

/// <summary><see cref="ICallDetectionAccess"/> of platforms without call detection, e.g. iOS.</summary>
public sealed class UnsupportedCallDetectionAccess : ICallDetectionAccess
{
    /// <inheritdoc />
    public bool IsSupported => false;

    /// <inheritdoc />
    public bool CanTrackCallState => false;

    /// <inheritdoc />
    public bool IsCallScreeningRoleHeld => false;

    /// <inheritdoc />
    public Task<bool> RequestCallStateAccessAsync() => Task.FromResult(false);

    /// <inheritdoc />
    public Task<bool> RequestCallScreeningRoleAsync() => Task.FromResult(false);
}
