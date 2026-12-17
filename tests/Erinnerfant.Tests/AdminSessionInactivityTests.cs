using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The caregiver mode stays open while it is used and ends after five idle minutes (issue #109).</summary>
public sealed class AdminSessionInactivityTests
{
    private const string AdminPin = "2580";

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly UserActivityMonitor _activity;
    private readonly SecurityService _security;
    private readonly AdminSessionService _session;

    public AdminSessionInactivityTests()
    {
        _activity = new UserActivityMonitor(_time);
        _security = new SecurityService(new Pbkdf2PinHasher(iterations: 1_000), new InMemorySecureKeyValueStore(), new FakeBiometricAuthService(), _time, NullLogger<SecurityService>.Instance);
        _session = new AdminSessionService(_security, _activity, _time, NullLogger<AdminSessionService>.Instance);
    }

    [Fact]
    public async Task Idle_LocksAfterTheTimeout()
    {
        await _session.CreateAdminPinAndUnlockAsync(AdminPin);

        _time.Advance(AdminSessionService.InactivityTimeout - TimeSpan.FromSeconds(1));
        Assert.True(_session.IsAdminUnlocked);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(_session.IsAdminUnlocked);
    }

    [Fact]
    public async Task Activity_KeepsTheSessionOpen()
    {
        await _session.CreateAdminPinAndUnlockAsync(AdminPin);

        for (var minute = 0; minute < 20; minute++)
        {
            _time.Advance(TimeSpan.FromMinutes(1));
            _activity.ReportActivity();
        }

        Assert.True(_session.IsAdminUnlocked);
    }

    [Fact]
    public async Task Idle_CountsFromTheLastActivity()
    {
        await _session.CreateAdminPinAndUnlockAsync(AdminPin);
        _time.Advance(TimeSpan.FromMinutes(4));
        _activity.ReportActivity();

        _time.Advance(TimeSpan.FromMinutes(1));
        Assert.True(_session.IsAdminUnlocked);

        _time.Advance(TimeSpan.FromMinutes(4));
        Assert.False(_session.IsAdminUnlocked);
    }

    [Fact]
    public async Task Unlock_CountsAsActivity()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        _time.Advance(TimeSpan.FromMinutes(10));

        await _session.UnlockAsync(AdminPin);
        _time.Advance(TimeSpan.FromMinutes(1));

        Assert.True(_session.IsAdminUnlocked);
    }

    [Fact]
    public async Task Lock_StopsTheTimer()
    {
        await _session.CreateAdminPinAndUnlockAsync(AdminPin);
        var changes = 0;
        _session.StateChanged += (_, _) => changes++;

        _session.Lock(AdminLockReason.Exited);
        _time.Advance(AdminSessionService.InactivityTimeout * 2);

        Assert.False(_session.IsAdminUnlocked);
        Assert.Equal(1, changes);
    }
}
