using Erinnerfant.Models;
using Erinnerfant.Services.Apps;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Notification badges on the app tiles of the start page and the app drawer (issue #65).</summary>
public sealed class AppNotificationBadgeTests
{
    private static readonly InstalledAppInfo WhatsApp = new("com.whatsapp", "WhatsApp");
    private static readonly InstalledAppInfo Files = new("com.sec.android.app.myfiles", "Eigene Dateien");
    private static readonly DateTime Now = new(2026, 12, 17, 18, 0, 0, DateTimeKind.Utc);

    private readonly FakeQuickLaunchAppSettingsService _quickLaunch = new();
    private readonly FakeAppNotificationBadgeService _badges = new() { HasAccess = true };
    private readonly FakeSettingsService _settings = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeAdminSession _session = new();

    [Fact]
    public void Count_SumsTheNumbersPerAppAndCountsANotificationWithoutNumberOnce()
    {
        var counts = AppNotificationBadges.Count(
        [
            Notification("a", WhatsApp.PackageName, number: 3),
            Notification("b", WhatsApp.PackageName),
            Notification("c", "com.google.android.gm", number: 0)
        ]);

        Assert.Equal(4, counts[WhatsApp.PackageName]);
        Assert.Equal(1, counts["com.google.android.gm"]);
    }

    [Fact]
    public void Count_LeavesOutOngoingNotificationsAndGroupSummaries()
    {
        var counts = AppNotificationBadges.Count(
        [
            Notification("music", "de.radio.android", ongoing: true),
            Notification("summary", WhatsApp.PackageName, number: 5, groupSummary: true),
            Notification("chat", WhatsApp.PackageName, number: 2)
        ]);

        Assert.False(counts.ContainsKey("de.radio.android"));
        Assert.Equal(2, counts[WhatsApp.PackageName]);
    }

    [Theory]
    [InlineData(0, "")]
    [InlineData(-1, "")]
    [InlineData(1, "1")]
    [InlineData(9, "9")]
    [InlineData(10, "9+")]
    [InlineData(482, "9+")]
    public void Format_CapsTheNumber(int count, string expected) =>
        Assert.Equal(expected, AppNotificationBadges.Format(count));

    [Fact]
    public void Service_CountsLiveAndRaisesOnlyOnRealChanges()
    {
        var source = new FakeActiveNotificationSource();
        var service = new AppNotificationBadgeService(source, NullLogger<AppNotificationBadgeService>.Instance);
        var raised = 0;
        service.BadgesChanged += (_, _) => raised++;

        source.Publish([Notification("a", WhatsApp.PackageName, number: 2)]);
        source.Publish([Notification("a", WhatsApp.PackageName, number: 2)]);

        Assert.Equal(2, service.Counts[WhatsApp.PackageName]);
        Assert.Equal(1, raised);

        source.Publish([]);
        Assert.Empty(service.Counts);
        Assert.Equal(2, raised);
    }

    [Fact]
    public void Service_WithoutConnectedListener_ShowsNoBadges()
    {
        var source = new FakeActiveNotificationSource();
        var service = new AppNotificationBadgeService(source, NullLogger<AppNotificationBadgeService>.Instance);
        source.Publish([Notification("a", WhatsApp.PackageName)]);

        source.Disconnect();

        Assert.Empty(service.Counts);
    }

    [Fact]
    public void Service_OnAnUnsupportedPlatform_ShowsNoBadges()
    {
        var service = new AppNotificationBadgeService(new UnsupportedActiveNotificationSource(), NullLogger<AppNotificationBadgeService>.Instance);

        Assert.False(service.IsSupported);
        Assert.False(service.HasAccess);
        Assert.Empty(service.Counts);
    }

    [Fact]
    public async Task Dashboard_ShowsTheCountOfEachAppAndFollowsChanges()
    {
        _badges.SetCounts(new Dictionary<string, int> { [WhatsApp.PackageName] = 3 });
        var vm = CreateDashboard();
        vm.Activate();

        await vm.LoadCommand.ExecuteAsync(null);

        var whatsApp = vm.Apps.Single(a => a.PackageName == WhatsApp.PackageName);
        var files = vm.Apps.Single(a => a.PackageName == Files.PackageName);
        Assert.True(whatsApp.HasBadge);
        Assert.Equal("3", whatsApp.BadgeText);
        Assert.Contains("3", whatsApp.AccessibleName, StringComparison.Ordinal);
        Assert.False(files.HasBadge);

        _badges.SetCounts(new Dictionary<string, int> { [WhatsApp.PackageName] = 12 });
        Assert.Equal("9+", whatsApp.BadgeText);

        _badges.SetCounts(new Dictionary<string, int>());
        Assert.False(whatsApp.HasBadge);
        vm.Deactivate();
    }

    [Fact]
    public async Task Dashboard_WithBadgesSwitchedOff_ShowsNone()
    {
        _quickLaunch.SetShowBadges(false);
        _badges.SetCounts(new Dictionary<string, int> { [WhatsApp.PackageName] = 3 });
        var vm = CreateDashboard();
        vm.Activate();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.All(vm.Apps, a => Assert.False(a.HasBadge));
        vm.Deactivate();
    }

    [Fact]
    public async Task Settings_SaveTheSwitchAndOfferTheAccessWhileItIsMissing()
    {
        _badges.HasAccess = false;
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.AreBadgesSupported);
        Assert.True(vm.ShowBadges);
        Assert.True(vm.NeedsBadgeAccess);

        vm.OpenBadgeAccessCommand.Execute(null);
        Assert.Equal(1, _badges.OpenAccessSettingsCount);

        vm.ShowBadges = false;
        Assert.False(_quickLaunch.ShowBadges);
        Assert.False(vm.NeedsBadgeAccess);
    }

    [Fact]
    public async Task Settings_WhileLocked_DoNotSaveTheSwitch()
    {
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);
        _session.IsAdminUnlocked = false;

        vm.ShowBadges = false;

        Assert.True(_quickLaunch.ShowBadges);
    }

    private static ActiveNotification Notification(string key, string package, int number = 0, bool ongoing = false, bool groupSummary = false) =>
        new(key, package, Now, null, number, ongoing, groupSummary);

    private DashboardAppsViewModel CreateDashboard()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Files.PackageName]);
        return new(
            _quickLaunch,
            _settings,
            new FakeInstalledAppCatalog(WhatsApp, Files),
            new FakeExternalAppLauncher(),
            new FakeAppUsageHistoryService(),
            _kiosk,
            new FakeExternalAppPolicy(_kiosk),
            new FakeNavigation(),
            _session,
            new InlineUiDispatcher(),
            _badges,
            NullLogger<DashboardAppsViewModel>.Instance);
    }

    private QuickLaunchSettingsViewModel CreateSettings() =>
        new(_quickLaunch, new FakeInstalledAppCatalog(WhatsApp, Files), new FakeExternalAppPolicy(_kiosk), _badges, _session, NullLogger<QuickLaunchSettingsViewModel>.Instance);
}

internal sealed class FakeActiveNotificationSource : IActiveNotificationSource
{
    public event EventHandler? Changed;

    public bool IsSupported => true;

    public bool HasAccess { get; set; } = true;

    public bool IsConnected { get; private set; }

    public IReadOnlyList<ActiveNotification> Notifications { get; private set; } = [];

    public void Publish(IReadOnlyList<ActiveNotification> notifications)
    {
        Notifications = notifications;
        IsConnected = true;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Disconnect()
    {
        Notifications = [];
        IsConnected = false;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void OpenAccessSettings()
    {
    }
}
