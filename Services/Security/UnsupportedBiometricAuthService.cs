namespace Erinnerfant.Services.Security;

/// <summary>
/// <see cref="IBiometricAuthService"/> for platforms without biometric support; the user PIN is used instead.
/// </summary>
public sealed class UnsupportedBiometricAuthService : IBiometricAuthService
{
    /// <inheritdoc />
    public Task<BiometricAvailability> GetAvailabilityAsync() => Task.FromResult(BiometricAvailability.Unsupported);

    /// <inheritdoc />
    public Task<BiometricAuthResult> AuthenticateAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(BiometricAuthResult.Unavailable);
}
