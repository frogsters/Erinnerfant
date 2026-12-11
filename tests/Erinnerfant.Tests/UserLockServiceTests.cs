using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class UserLockServiceTests
{
    private const string AdminPin = "2580";
    private const string UserPin = "1379";

    private readonly FakeBiometricAuthService _biometrics = new();
    private readonly SecurityService _security;
    private readonly UserLockService _lock;
    private int _stateChanges;

    public UserLockServiceTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        _security = new SecurityService(new Pbkdf2PinHasher(iterations: 1_000), new InMemorySecureKeyValueStore(), _biometrics, time, NullLogger<SecurityService>.Instance);
        _lock = new UserLockService(_security, _biometrics, NullLogger<UserLockService>.Instance);
        _lock.StateChanged += (_, _) => _stateChanges++;
    }

    [Fact]
    public async Task WithoutUserPin_AppOpensDirectly()
    {
        Assert.False(await _lock.LockIfEnabledAsync());
        Assert.False(_lock.IsLocked);
        Assert.Equal(0, _stateChanges);
    }

    [Fact]
    public async Task WithUserPin_AppStartsLocked()
    {
        await _security.SetPinAsync(PinKind.User, UserPin);

        Assert.True(await _lock.LockIfEnabledAsync());
        Assert.True(_lock.IsLocked);
        Assert.Equal(1, _stateChanges);
    }

    [Fact]
    public async Task BiometricsSucceeded_Unlocks()
    {
        await SetUpUserPinAndBiometricsAsync();

        Assert.Equal(BiometricAuthResult.Succeeded, await _lock.TryUnlockWithBiometricsAsync());
        Assert.False(_lock.IsLocked);
    }

    [Theory]
    [InlineData(BiometricAuthResult.Failed)]
    [InlineData(BiometricAuthResult.Canceled)]
    [InlineData(BiometricAuthResult.Error)]
    [InlineData(BiometricAuthResult.Unavailable)]
    public async Task BiometricsNotSucceeded_StaysLockedAndUserPinFallbackUnlocks(BiometricAuthResult biometricResult)
    {
        await SetUpUserPinAndBiometricsAsync();
        _biometrics.NextResult = biometricResult;

        Assert.Equal(biometricResult, await _lock.TryUnlockWithBiometricsAsync());
        Assert.True(_lock.IsLocked);

        Assert.True((await _lock.UnlockWithPinAsync(UserPin)).Succeeded);
        Assert.False(_lock.IsLocked);
    }

    [Fact]
    public async Task BiometricsDisabled_NoPromptAndUserPinUnlocks()
    {
        await _security.SetPinAsync(PinKind.User, UserPin);
        await _lock.LockIfEnabledAsync();

        Assert.False(await _lock.IsBiometricUnlockAvailableAsync());
        Assert.Equal(BiometricAuthResult.Unavailable, await _lock.TryUnlockWithBiometricsAsync());
        Assert.Equal(0, _biometrics.PromptCount);
        Assert.True((await _lock.UnlockWithPinAsync(UserPin)).Succeeded);
    }

    [Fact]
    public async Task BiometricsEnabledButNoLongerEnrolled_FallsBackWithoutPrompt()
    {
        await SetUpUserPinAndBiometricsAsync();
        _biometrics.Availability = BiometricAvailability.NotEnrolled;
        var promptsBefore = _biometrics.PromptCount;

        Assert.Equal(BiometricAuthResult.Unavailable, await _lock.TryUnlockWithBiometricsAsync());
        Assert.Equal(promptsBefore, _biometrics.PromptCount);
        Assert.True(_lock.IsLocked);
    }

    [Fact]
    public async Task AdminPin_DoesNotUnlockUserTier()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        await _security.SetPinAsync(PinKind.User, UserPin);
        await _lock.LockIfEnabledAsync();

        Assert.Equal(PinVerificationStatus.WrongPin, (await _lock.UnlockWithPinAsync(AdminPin)).Status);
        Assert.True(_lock.IsLocked);
    }

    [Fact]
    public async Task WrongUserPin_StaysLocked()
    {
        await _security.SetPinAsync(PinKind.User, UserPin);
        await _lock.LockIfEnabledAsync();

        var result = await _lock.UnlockWithPinAsync("0000");

        Assert.Equal(PinVerificationStatus.WrongPin, result.Status);
        Assert.True(_lock.IsLocked);
    }

    private async Task SetUpUserPinAndBiometricsAsync()
    {
        await _security.SetPinAsync(PinKind.User, UserPin);
        Assert.Equal(BiometricSetupResult.Enabled, await _security.SetBiometricUnlockEnabledAsync(true));
        await _lock.LockIfEnabledAsync();
    }
}
