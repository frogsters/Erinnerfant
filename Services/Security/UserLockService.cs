using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Security;

/// <summary>
/// Default <see cref="IUserLockService"/> combining <see cref="IBiometricAuthService"/> and the user PIN.
/// </summary>
public sealed class UserLockService : IUserLockService
{
    private readonly ISecurityService _security;
    private readonly IBiometricAuthService _biometrics;
    private readonly ILogger<UserLockService> _logger;
    private volatile bool _isLocked;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserLockService"/> class.
    /// </summary>
    public UserLockService(ISecurityService security, IBiometricAuthService biometrics, ILogger<UserLockService> logger)
    {
        _security = security;
        _biometrics = biometrics;
        _logger = logger;
    }

    /// <inheritdoc />
    public event EventHandler? StateChanged;

    /// <inheritdoc />
    public bool IsLocked => _isLocked;

    /// <inheritdoc />
    public async Task<bool> LockIfEnabledAsync()
    {
        if (await _security.HasPinAsync(PinKind.User).ConfigureAwait(false))
        {
            SetLocked(true);
        }

        return _isLocked;
    }

    /// <inheritdoc />
    public async Task<bool> IsBiometricUnlockAvailableAsync() =>
        await _security.IsBiometricUnlockEnabledAsync().ConfigureAwait(false)
        && await _biometrics.GetAvailabilityAsync().ConfigureAwait(false) == BiometricAvailability.Available;

    /// <inheritdoc />
    public async Task<BiometricAuthResult> TryUnlockWithBiometricsAsync(CancellationToken cancellationToken = default)
    {
        if (!await IsBiometricUnlockAvailableAsync().ConfigureAwait(false))
        {
            return BiometricAuthResult.Unavailable;
        }

        var result = await _biometrics.AuthenticateAsync(cancellationToken).ConfigureAwait(false);
        if (result == BiometricAuthResult.Succeeded)
        {
            SetLocked(false);
            _logger.LogInformation("User tier unlocked with biometrics");
        }
        else
        {
            _logger.LogInformation("Biometric unlock not successful ({Result}); falling back to the user PIN", result);
        }

        return result;
    }

    /// <inheritdoc />
    public async Task<PinVerificationResult> UnlockWithPinAsync(string userPin)
    {
        var result = await _security.VerifyPinAsync(PinKind.User, userPin).ConfigureAwait(false);
        if (result.Succeeded)
        {
            SetLocked(false);
            _logger.LogInformation("User tier unlocked with the user PIN");
        }

        return result;
    }

    private void SetLocked(bool locked)
    {
        if (_isLocked == locked)
        {
            return;
        }

        _isLocked = locked;
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
