using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class SecurityServiceTests
{
    private const string AdminPin = "2580";
    private const string UserPin = "1379";

    private readonly InMemorySecureKeyValueStore _store = new();
    private readonly FakeBiometricAuthService _biometrics = new();
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
    private readonly SecurityService _service;

    public SecurityServiceTests()
    {
        _service = new SecurityService(new Pbkdf2PinHasher(iterations: 1_000), _store, _biometrics, _time, NullLogger<SecurityService>.Instance);
    }

    [Theory]
    [InlineData(PinKind.Admin)]
    [InlineData(PinKind.User)]
    public async Task NoPinSetUp_VerifyReportsNotConfigured(PinKind kind)
    {
        Assert.False(await _service.HasPinAsync(kind));
        Assert.Equal(PinVerificationStatus.NotConfigured, (await _service.VerifyPinAsync(kind, "1234")).Status);
    }

    [Fact]
    public async Task SetPinAsync_StoresOnlySaltedHashes()
    {
        await _service.SetPinAsync(PinKind.Admin, AdminPin);
        await _service.SetPinAsync(PinKind.User, UserPin);

        Assert.True(await _service.HasPinAsync(PinKind.Admin));
        Assert.True(await _service.HasPinAsync(PinKind.User));
        Assert.Equal(2, _store.Values.Count);
        Assert.All(_store.Values.Values, v => Assert.StartsWith("pbkdf2-sha256$", v));
        Assert.DoesNotContain(_store.Values.Values, v => v.Contains(AdminPin) || v.Contains(UserPin));
    }

    [Fact]
    public async Task AdminAndUserPin_AreVerifiedSeparately()
    {
        await _service.SetPinAsync(PinKind.Admin, AdminPin);
        await _service.SetPinAsync(PinKind.User, UserPin);

        Assert.True((await _service.VerifyPinAsync(PinKind.Admin, AdminPin)).Succeeded);
        Assert.True((await _service.VerifyPinAsync(PinKind.User, UserPin)).Succeeded);
        Assert.Equal(PinVerificationStatus.WrongPin, (await _service.VerifyPinAsync(PinKind.Admin, UserPin)).Status);
        Assert.Equal(PinVerificationStatus.WrongPin, (await _service.VerifyPinAsync(PinKind.User, AdminPin)).Status);
    }

    [Fact]
    public async Task UserPin_NeverUnlocksAdminWhenOnlyUserPinExists()
    {
        await _service.SetPinAsync(PinKind.User, UserPin);

        Assert.Equal(PinVerificationStatus.NotConfigured, (await _service.VerifyPinAsync(PinKind.Admin, UserPin)).Status);
    }

    [Theory]
    [InlineData(PinKind.Admin, PinKind.User)]
    [InlineData(PinKind.User, PinKind.Admin)]
    public async Task SetPinAsync_SameAsOtherTier_IsRejected(PinKind first, PinKind second)
    {
        await _service.SetPinAsync(first, "4444");

        Assert.Equal(PinChangeResult.SameAsOtherPin, await _service.SetPinAsync(second, "4444"));
        Assert.False(await _service.HasPinAsync(second));
    }

    [Theory]
    [InlineData("")]
    [InlineData("123")]
    [InlineData("12345")]
    [InlineData("12a4")]
    public async Task SetPinAsync_MalformedPin_IsRejected(string pin)
    {
        Assert.Equal(PinChangeResult.InvalidFormat, await _service.SetPinAsync(PinKind.Admin, pin));
        Assert.False(await _service.HasPinAsync(PinKind.Admin));
    }

    [Fact]
    public async Task VerifyPinAsync_MalformedPin_IsReportedWithoutCountingAsAttempt()
    {
        await _service.SetPinAsync(PinKind.Admin, AdminPin);

        Assert.Equal(PinVerificationStatus.InvalidFormat, (await _service.VerifyPinAsync(PinKind.Admin, "12")).Status);
        Assert.Equal(SecurityService.MaxFailedAttempts - 1, (await _service.VerifyPinAsync(PinKind.Admin, "0000")).RemainingAttempts);
    }

    [Fact]
    public async Task SetPinAsync_ChangesPin()
    {
        await _service.SetPinAsync(PinKind.Admin, AdminPin);

        Assert.Equal(PinChangeResult.Saved, await _service.SetPinAsync(PinKind.Admin, "8642"));

        Assert.Equal(PinVerificationStatus.WrongPin, (await _service.VerifyPinAsync(PinKind.Admin, AdminPin)).Status);
        Assert.True((await _service.VerifyPinAsync(PinKind.Admin, "8642")).Succeeded);
    }

    [Fact]
    public async Task WrongAttempts_LockOutOnlyThatPinUntilTimeoutPasses()
    {
        await _service.SetPinAsync(PinKind.Admin, AdminPin);
        await _service.SetPinAsync(PinKind.User, UserPin);

        for (var attempt = 1; attempt < SecurityService.MaxFailedAttempts; attempt++)
        {
            var wrong = await _service.VerifyPinAsync(PinKind.Admin, "0000");
            Assert.Equal(PinVerificationStatus.WrongPin, wrong.Status);
            Assert.Equal(SecurityService.MaxFailedAttempts - attempt, wrong.RemainingAttempts);
        }

        var locked = await _service.VerifyPinAsync(PinKind.Admin, "0000");
        Assert.Equal(PinVerificationStatus.LockedOut, locked.Status);
        Assert.Equal(SecurityService.LockoutDuration, locked.RetryAfter);

        Assert.Equal(PinVerificationStatus.LockedOut, (await _service.VerifyPinAsync(PinKind.Admin, AdminPin)).Status);
        Assert.True((await _service.VerifyPinAsync(PinKind.User, UserPin)).Succeeded);

        _time.Now += SecurityService.LockoutDuration;
        Assert.True((await _service.VerifyPinAsync(PinKind.Admin, AdminPin)).Succeeded);
    }

    [Fact]
    public async Task SuccessfulAttempt_ResetsWrongAttemptCounter()
    {
        await _service.SetPinAsync(PinKind.User, UserPin);
        await _service.VerifyPinAsync(PinKind.User, "0000");
        await _service.VerifyPinAsync(PinKind.User, "0000");

        await _service.VerifyPinAsync(PinKind.User, UserPin);

        Assert.Equal(SecurityService.MaxFailedAttempts - 1, (await _service.VerifyPinAsync(PinKind.User, "0000")).RemainingAttempts);
    }

    [Fact]
    public async Task EnableBiometrics_WithoutUserPin_IsRefused()
    {
        Assert.Equal(BiometricSetupResult.UserPinRequired, await _service.SetBiometricUnlockEnabledAsync(true));
        Assert.False(await _service.IsBiometricUnlockEnabledAsync());
        Assert.Equal(0, _biometrics.PromptCount);
    }

    [Theory]
    [InlineData(BiometricAvailability.NotEnrolled)]
    [InlineData(BiometricAvailability.NoHardware)]
    [InlineData(BiometricAvailability.Unsupported)]
    public async Task EnableBiometrics_Unavailable_IsRefused(BiometricAvailability availability)
    {
        await _service.SetPinAsync(PinKind.User, UserPin);
        _biometrics.Availability = availability;

        Assert.Equal(BiometricSetupResult.Unavailable, await _service.SetBiometricUnlockEnabledAsync(true));
        Assert.False(await _service.IsBiometricUnlockEnabledAsync());
    }

    [Theory]
    [InlineData(BiometricAuthResult.Canceled)]
    [InlineData(BiometricAuthResult.Failed)]
    [InlineData(BiometricAuthResult.Error)]
    public async Task EnableBiometrics_ConfirmationNotSucceeded_IsRefused(BiometricAuthResult result)
    {
        await _service.SetPinAsync(PinKind.User, UserPin);
        _biometrics.NextResult = result;

        Assert.Equal(BiometricSetupResult.NotConfirmed, await _service.SetBiometricUnlockEnabledAsync(true));
        Assert.False(await _service.IsBiometricUnlockEnabledAsync());
    }

    [Fact]
    public async Task EnableAndDisableBiometrics_WithUserPin()
    {
        await _service.SetPinAsync(PinKind.User, UserPin);

        Assert.Equal(BiometricSetupResult.Enabled, await _service.SetBiometricUnlockEnabledAsync(true));
        Assert.True(await _service.IsBiometricUnlockEnabledAsync());
        Assert.Equal(1, _biometrics.PromptCount);

        Assert.Equal(BiometricSetupResult.Disabled, await _service.SetBiometricUnlockEnabledAsync(false));
        Assert.False(await _service.IsBiometricUnlockEnabledAsync());
    }

    [Fact]
    public async Task RemoveUserPin_AlsoDisablesBiometricsAndKeepsAdminPin()
    {
        await _service.SetPinAsync(PinKind.Admin, AdminPin);
        await _service.SetPinAsync(PinKind.User, UserPin);
        await _service.SetBiometricUnlockEnabledAsync(true);

        await _service.RemoveUserPinAsync();

        Assert.False(await _service.HasPinAsync(PinKind.User));
        Assert.False(await _service.IsBiometricUnlockEnabledAsync());
        Assert.True((await _service.VerifyPinAsync(PinKind.Admin, AdminPin)).Succeeded);
    }
}
