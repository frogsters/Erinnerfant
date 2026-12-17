using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class AdminSessionServiceTests
{
    private const string AdminPin = "2580";
    private const string UserPin = "1379";

    private readonly FakeBiometricAuthService _biometrics = new();
    private readonly SecurityService _security;
    private readonly AdminSessionService _session;
    private int _stateChanges;

    public AdminSessionServiceTests()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));
        _security = new SecurityService(new Pbkdf2PinHasher(iterations: 1_000), new InMemorySecureKeyValueStore(), _biometrics, time, NullLogger<SecurityService>.Instance);
        _session = new AdminSessionService(_security, new UserActivityMonitor(time), time, NullLogger<AdminSessionService>.Instance);
        _session.StateChanged += (_, _) => _stateChanges++;
    }

    [Fact]
    public void Session_StartsLocked()
    {
        Assert.False(_session.IsAdminUnlocked);
    }

    [Fact]
    public async Task CreateAdminPinAndUnlock_FirstUse_SetsPinAndUnlocks()
    {
        Assert.False(await _session.IsAdminPinConfiguredAsync());

        Assert.Equal(PinChangeResult.Saved, await _session.CreateAdminPinAndUnlockAsync(AdminPin));

        Assert.True(await _session.IsAdminPinConfiguredAsync());
        Assert.True(_session.IsAdminUnlocked);
        Assert.Equal(1, _stateChanges);
    }

    [Fact]
    public async Task CreateAdminPinAndUnlock_MalformedPin_StaysLocked()
    {
        Assert.Equal(PinChangeResult.InvalidFormat, await _session.CreateAdminPinAndUnlockAsync("12"));

        Assert.False(_session.IsAdminUnlocked);
        Assert.False(await _session.IsAdminPinConfiguredAsync());
    }

    [Fact]
    public async Task CreateAdminPinAndUnlock_PinExists_Throws()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _session.CreateAdminPinAndUnlockAsync("1111"));
        Assert.False(_session.IsAdminUnlocked);
        Assert.True((await _security.VerifyPinAsync(PinKind.Admin, AdminPin)).Succeeded);
    }

    [Fact]
    public async Task Unlock_CorrectAdminPin_Unlocks()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);

        var result = await _session.UnlockAsync(AdminPin);

        Assert.True(result.Succeeded);
        Assert.True(_session.IsAdminUnlocked);
        Assert.Equal(1, _stateChanges);
    }

    [Fact]
    public async Task Unlock_WrongPinOrUserPin_StaysLocked()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        await _security.SetPinAsync(PinKind.User, UserPin);

        Assert.Equal(PinVerificationStatus.WrongPin, (await _session.UnlockAsync("0000")).Status);
        Assert.Equal(PinVerificationStatus.WrongPin, (await _session.UnlockAsync(UserPin)).Status);

        Assert.False(_session.IsAdminUnlocked);
        Assert.Equal(0, _stateChanges);
    }

    [Fact]
    public async Task Biometrics_NeverUnlockTheAdminTier()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        await _security.SetPinAsync(PinKind.User, UserPin);
        await _security.SetBiometricUnlockEnabledAsync(true);
        var promptsBefore = _biometrics.PromptCount;

        await _session.UnlockAsync("0000");
        var userLock = new UserLockService(_security, _biometrics, NullLogger<UserLockService>.Instance);
        await userLock.LockIfEnabledAsync();
        await userLock.TryUnlockWithBiometricsAsync();

        Assert.False(userLock.IsLocked);
        Assert.False(_session.IsAdminUnlocked);
        Assert.Equal(promptsBefore + 1, _biometrics.PromptCount);
    }

    [Fact]
    public void AdminSession_DoesNotDependOnBiometrics()
    {
        var parameterTypes = typeof(AdminSessionService).GetConstructors()
            .SelectMany(c => c.GetParameters())
            .Select(p => p.ParameterType);

        Assert.DoesNotContain(typeof(IBiometricAuthService), parameterTypes);
    }

    [Theory]
    [InlineData(AdminLockReason.Exited)]
    [InlineData(AdminLockReason.AppBackgrounded)]
    public async Task Lock_LocksUnlockedSession(AdminLockReason reason)
    {
        await _session.CreateAdminPinAndUnlockAsync(AdminPin);

        _session.Lock(reason);

        Assert.False(_session.IsAdminUnlocked);
        Assert.Equal(2, _stateChanges);
    }

    [Fact]
    public void Lock_AlreadyLocked_RaisesNoEvent()
    {
        _session.Lock(AdminLockReason.AppBackgrounded);

        Assert.False(_session.IsAdminUnlocked);
        Assert.Equal(0, _stateChanges);
    }

    [Fact]
    public async Task UnlockAgainAfterLock_RequiresAdminPin()
    {
        await _session.CreateAdminPinAndUnlockAsync(AdminPin);
        _session.Lock(AdminLockReason.AppBackgrounded);

        Assert.False((await _session.UnlockAsync("9999")).Succeeded);
        Assert.False(_session.IsAdminUnlocked);
        Assert.True((await _session.UnlockAsync(AdminPin)).Succeeded);
        Assert.True(_session.IsAdminUnlocked);
    }
}
