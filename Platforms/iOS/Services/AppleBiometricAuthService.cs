using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Security;
using LocalAuthentication;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.iOS.Services;

/// <summary>
/// <see cref="IBiometricAuthService"/> using Face ID / Touch ID via <see cref="LAContext"/>.
/// </summary>
/// <remarks>
/// Uses <see cref="LAPolicy.DeviceOwnerAuthenticationWithBiometrics"/> without the device passcode,
/// so the fallback button leads to the app's own user PIN.
/// </remarks>
public sealed class AppleBiometricAuthService : IBiometricAuthService
{
    private readonly ILogger<AppleBiometricAuthService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AppleBiometricAuthService"/> class.
    /// </summary>
    public AppleBiometricAuthService(ILogger<AppleBiometricAuthService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public Task<BiometricAvailability> GetAvailabilityAsync()
    {
        using var context = new LAContext();
        if (context.CanEvaluatePolicy(LAPolicy.DeviceOwnerAuthenticationWithBiometrics, out var error))
        {
            return Task.FromResult(BiometricAvailability.Available);
        }

        return Task.FromResult(error is not null && (LAStatus)(long)error.Code == LAStatus.BiometryNotEnrolled
            ? BiometricAvailability.NotEnrolled
            : BiometricAvailability.NoHardware);
    }

    /// <inheritdoc />
    public async Task<BiometricAuthResult> AuthenticateAsync(CancellationToken cancellationToken = default)
    {
        using var context = new LAContext
        {
            LocalizedFallbackTitle = AppResources.BiometricPromptUsePin,
            LocalizedCancelTitle = AppResources.CommonCancel
        };
        await using var registration = cancellationToken.Register(context.Invalidate);

        try
        {
            var (succeeded, error) = await context.EvaluatePolicyAsync(
                LAPolicy.DeviceOwnerAuthenticationWithBiometrics,
                AppResources.BiometricPromptSubtitle);
            if (succeeded)
            {
                return BiometricAuthResult.Succeeded;
            }

            return error is null ? BiometricAuthResult.Error : (LAStatus)(long)error.Code switch
            {
                LAStatus.UserCancel or LAStatus.AppCancel or LAStatus.SystemCancel or LAStatus.UserFallback => BiometricAuthResult.Canceled,
                LAStatus.AuthenticationFailed or LAStatus.BiometryLockout => BiometricAuthResult.Failed,
                LAStatus.BiometryNotAvailable or LAStatus.BiometryNotEnrolled => BiometricAuthResult.Unavailable,
                _ => BiometricAuthResult.Error
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Biometric prompt failed");
            return BiometricAuthResult.Error;
        }
    }
}
