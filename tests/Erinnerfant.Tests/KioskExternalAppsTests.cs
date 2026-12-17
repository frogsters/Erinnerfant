using Erinnerfant.Models;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// No other apps are offered while the kiosk mode is active (issue #52): the policy that follows the kiosk state, the
/// start page section and app drawer reacting live, and the hint of the admin settings.
/// </summary>
public sealed class KioskExternalAppsTests
{
    private static readonly InstalledAppInfo WhatsApp = new("com.whatsapp", "WhatsApp", "/cache/app-icons/com.whatsapp.png");
    private static readonly InstalledAppInfo Camera = new("com.sec.android.app.camera", "Kamera");

    private readonly FakeKioskService _kiosk = new();
    private readonly FakeKioskStatusService _status = new();
    private readonly FakeQuickLaunchAppSettingsService _quickLaunch = new();
    private readonly FakeAppNotificationBadgeService _badges = new();
    private readonly FakeInstalledAppCatalog _catalog = new(WhatsApp, Camera);
    private readonly FakeExternalAppLauncher _launcher = new();
    private readonly FakeExternalAppPolicy _fakePolicy;
    private readonly FakeSettingsService _settings = new();
    private readonly FakeAdminSession _session = new();

    public KioskExternalAppsTests()
    {
        _fakePolicy = new FakeExternalAppPolicy(_kiosk);
    }

    // Policy

    [Theory]
    [InlineData(KioskLockState.Inactive, true)]
    [InlineData(KioskLockState.Pinned, false)]
    [InlineData(KioskLockState.Locked, false)]
    public void Policy_AllowsOtherAppsOnlyWhileTheKioskModeIsInactive(KioskLockState state, bool expected)
    {
        _kiosk.LockState = state;

        Assert.Equal(expected, new KioskExternalAppPolicy(_kiosk, _status).AreExternalAppsAllowed);
    }

    [Fact]
    public void Policy_RaisesChangedWhenTheKioskModeStartsAndEnds()
    {
        var policy = new KioskExternalAppPolicy(_kiosk, _status);
        var changes = 0;
        policy.Changed += (_, _) => changes++;

        _kiosk.LockState = KioskLockState.Pinned;
        _status.Raise();
        Assert.Equal(1, changes);
        Assert.False(policy.AreExternalAppsAllowed);

        _kiosk.LockState = KioskLockState.Inactive;
        _status.Raise();
        Assert.Equal(2, changes);
        Assert.True(policy.AreExternalAppsAllowed);
    }

    [Fact]
    public void Policy_IgnoresStatusChangesWithTheSameKioskState()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        var policy = new KioskExternalAppPolicy(_kiosk, _status);
        var changes = 0;
        policy.Changed += (_, _) => changes++;

        // The clock and battery of the status bar change every minute while the kiosk mode stays on.
        _status.Raise();
        _status.Raise();

        Assert.Equal(0, changes);
    }

    [Fact]
    public void Policy_ReportsAChangeAfterAReaderSawTheStateWhileThePollWasStopped()
    {
        var policy = new KioskExternalAppPolicy(_kiosk, _status);
        var changes = 0;
        policy.Changed += (_, _) => changes++;

        // The app was in the background, so no event arrived, but a view read the state when it came back.
        _kiosk.LockState = KioskLockState.Pinned;
        Assert.False(policy.AreExternalAppsAllowed);
        _kiosk.LockState = KioskLockState.Inactive;
        _status.Raise();

        Assert.Equal(1, changes);
    }

    // Start page section

    [Fact]
    public async Task Section_OutsideTheKioskMode_ShowsTheChosenApps()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName]);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.AreExternalAppsAllowed);
        Assert.True(vm.IsSectionVisible);
        Assert.Equal(2, vm.Apps.Count);
        Assert.True(vm.ShowTiles);
    }

    [Theory]
    [InlineData(KioskLockState.Pinned)]
    [InlineData(KioskLockState.Locked)]
    public async Task Section_InTheKioskMode_OffersNoAppsAtAll(KioskLockState state)
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName]);
        _kiosk.LockState = state;
        _kiosk.IsDefaultHomeApp = true;
        _settings.Save(_settings.Current with { SimpleView = true });
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        AssertNothingOffered(vm);
    }

    [Fact]
    public async Task Section_InTheKioskMode_HidesTheSetupHintForTheAdminToo()
    {
        _kiosk.LockState = KioskLockState.Pinned;
        _session.IsAdminUnlocked = true;
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.ShowSetupHint);
        Assert.False(vm.IsSectionVisible);
    }

    [Fact]
    public async Task Section_InTheKioskMode_DoesNotReadTheInstalledApps()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _kiosk.LockState = KioskLockState.Pinned;
        _catalog.Failure = new InvalidOperationException("must not be read");
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.HasError);
        AssertNothingOffered(vm);
    }

    [Fact]
    public async Task Section_FollowsTheKioskModeLive()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName]);
        var vm = CreateDashboard();
        vm.Activate();
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.IsSectionVisible);

        _kiosk.LockState = KioskLockState.Pinned;
        _fakePolicy.Raise();
        AssertNothingOffered(vm);

        _kiosk.LockState = KioskLockState.Inactive;
        _fakePolicy.Raise();
        Assert.True(vm.IsSectionVisible);
        Assert.Equal(2, vm.Apps.Count);
        Assert.True(vm.ShowTiles);
    }

    [Fact]
    public async Task Section_WhenTheKioskModeStarts_ClosesAnOpenDrawer()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _settings.Save(_settings.Current with { SimpleView = true });
        var vm = CreateDashboard();
        vm.Activate();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.OpenDrawerCommand.Execute(null);
        Assert.True(vm.IsDrawerOpen);

        _kiosk.LockState = KioskLockState.Pinned;
        _fakePolicy.Raise();

        Assert.False(vm.IsDrawerOpen);
        Assert.False(vm.ShowDrawerButton);
    }

    [Fact]
    public async Task Tile_TappedJustAfterTheKioskModeStarted_DoesNotStartTheApp()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        var tile = vm.Apps.Single();

        // No status update arrived yet: the tap itself checks the state again.
        _kiosk.LockState = KioskLockState.Pinned;
        await tile.OpenCommand.ExecuteAsync(null);

        Assert.Empty(_launcher.Launched);
        AssertNothingOffered(vm);
    }

    [Fact]
    public async Task Section_AfterDeactivate_NoLongerFollowsTheKioskMode()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        var vm = CreateDashboard();
        vm.Activate();
        Assert.Equal(1, _fakePolicy.Subscribers);

        vm.Deactivate();

        Assert.Equal(0, _fakePolicy.Subscribers);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.IsSectionVisible);
    }

    // Admin settings

    [Theory]
    [InlineData(KioskLockState.Inactive, false)]
    [InlineData(KioskLockState.Pinned, true)]
    public async Task Settings_ExplainThatAppsAreHiddenWhileTheKioskModeIsActive(KioskLockState state, bool expected)
    {
        _kiosk.LockState = state;
        var vm = new QuickLaunchSettingsViewModel(_quickLaunch, _catalog, _fakePolicy, _badges, _session, NullLogger<QuickLaunchSettingsViewModel>.Instance);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(expected, vm.IsKioskActive);
        Assert.NotEmpty(vm.Options);
    }

    private static void AssertNothingOffered(DashboardAppsViewModel vm)
    {
        Assert.False(vm.AreExternalAppsAllowed);
        Assert.False(vm.IsSectionVisible);
        Assert.False(vm.ShowTiles);
        Assert.False(vm.ShowDrawerButton);
        Assert.False(vm.IsDrawerOpen);
        Assert.Empty(vm.Apps);
        Assert.Empty(vm.Rows);
        Assert.Empty(vm.DrawerRows);
    }

    private DashboardAppsViewModel CreateDashboard() =>
        new(_quickLaunch, _settings, _catalog, _launcher, new FakeAppUsageHistoryService(), _kiosk, _fakePolicy, new FakeNavigation(), _session, new InlineUiDispatcher(), _badges, NullLogger<DashboardAppsViewModel>.Instance);
}

internal sealed class FakeKioskStatusService : IKioskStatusService
{
    public event EventHandler? Changed;

    public bool IsVisible => Current is not null;

    public KioskStatusPresentation? Current => null;

    public void Start()
    {
    }

    public void Stop()
    {
    }

    public void Refresh()
    {
    }

    public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}
