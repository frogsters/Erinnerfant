using Erinnerfant.Services.Security;

namespace Erinnerfant.Tests;

/// <summary>
/// <see cref="IBiometricAuthService"/> returning configurable results and counting prompts.
/// </summary>
internal sealed class FakeBiometricAuthService : IBiometricAuthService
{
    public BiometricAvailability Availability { get; set; } = BiometricAvailability.Available;

    public BiometricAuthResult NextResult { get; set; } = BiometricAuthResult.Succeeded;

    public int PromptCount { get; private set; }

    public Task<BiometricAvailability> GetAvailabilityAsync() => Task.FromResult(Availability);

    public Task<BiometricAuthResult> AuthenticateAsync(CancellationToken cancellationToken = default)
    {
        PromptCount++;
        return Task.FromResult(NextResult);
    }
}
