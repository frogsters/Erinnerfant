using Erinnerfant.Resources.Strings;
using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Navigation;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Quick-launch apps of the start page (issue #38): stored order, kiosk-aware launching (issue #30), the favorites and the
/// full-screen app drawer "Alle Apps" of the start page (issue #65), and the admin settings in the fixed "Sehr klein" size
/// (issue #23).
/// </summary>
public sealed class QuickLaunchTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";
    private static readonly InstalledAppInfo WhatsApp = new("com.whatsapp", "WhatsApp", "/cache/app-icons/com.whatsapp.png");
    private static readonly InstalledAppInfo Camera = new("com.sec.android.app.camera", "Kamera");
    private static readonly InstalledAppInfo Gallery = new("com.sec.android.gallery3d", "Galerie");
    private static readonly InstalledAppInfo Phone = new("com.samsung.android.dialer", "Telefon");
    private static readonly InstalledAppInfo Radio = new("de.radio.android", "radio.de");

    private readonly FakeQuickLaunchAppSettingsService _quickLaunch = new();
    private readonly FakeAppNotificationBadgeService _badges = new();
    private readonly FakeSettingsService _settings = new();
    private readonly FakeInstalledAppCatalog _catalog = new(WhatsApp, Camera, Gallery, Phone, Radio);
    private readonly FakeExternalAppLauncher _launcher = new();
    private readonly FakeAppUsageHistoryService _usageHistory = new();
    private readonly FakeKioskService _kiosk = new();
    private readonly FakeExternalAppPolicy _policy;
    private readonly FakeAdminSession _session = new();
    private readonly FakeNavigation _navigation = new();

    public QuickLaunchTests()
    {
        _policy = new FakeExternalAppPolicy(_kiosk);
    }

    // Settings storage

    [Fact]
    public void Storage_WithoutStoredValue_ChoosesNoApps()
    {
        Assert.Empty(QuickLaunchAppSettingsStorage.FromStoredValue(null, NullLogger.Instance));
        Assert.Empty(QuickLaunchAppSettingsStorage.FromStoredValue("  ", NullLogger.Instance));
    }

    [Fact]
    public void Storage_RoundTripsThePackagesInTheirExactOrder()
    {
        string[] chosen = ["de.radio.android", "com.whatsapp", "com.sec.android.app.camera"];

        var stored = QuickLaunchAppSettingsStorage.ToStoredValue(chosen);
        var read = QuickLaunchAppSettingsStorage.FromStoredValue(stored, NullLogger.Instance);

        Assert.Equal(chosen, read);
    }

    [Fact]
    public void Storage_DropsInvalidAndDuplicatePackageNames()
    {
        var read = QuickLaunchAppSettingsStorage.FromStoredValue("com.whatsapp, nonsense,,com.whatsapp,1bad.name,de.radio.android", NullLogger.Instance);

        Assert.Equal(["com.whatsapp", "de.radio.android"], read);
    }

    [Theory]
    [InlineData("com.whatsapp", true)]
    [InlineData("de.radio_de.app2", true)]
    [InlineData("whatsapp", false)]
    [InlineData("com..whatsapp", false)]
    [InlineData("com.what sapp", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Storage_ValidatesAndroidPackageNames(string? name, bool valid)
    {
        Assert.Equal(valid, QuickLaunchAppSettingsStorage.IsValidPackageName(name));
    }

    [Fact]
    public void Favorites_NeverSaved_KeepEveryApprovedAppOnTheStartPage()
    {
        string[] approved = ["com.whatsapp", "de.radio.android"];

        Assert.Equal(approved, QuickLaunchAppSettingsStorage.FavoritesFromStoredValue(null, approved, NullLogger.Instance));
    }

    [Fact]
    public void Favorites_Stored_KeepOnlyApprovedAppsInTheApprovedOrder()
    {
        string[] approved = ["com.whatsapp", "de.radio.android", "com.sec.android.app.camera"];

        var read = QuickLaunchAppSettingsStorage.FavoritesFromStoredValue("com.sec.android.app.camera,com.gone.app,com.whatsapp", approved, NullLogger.Instance);

        Assert.Equal(["com.whatsapp", "com.sec.android.app.camera"], read);
        Assert.Empty(QuickLaunchAppSettingsStorage.FavoritesFromStoredValue(string.Empty, approved, NullLogger.Instance));
    }

    [Fact]
    public void Favorites_UseTheirOwnAdditiveKey()
    {
        Assert.Equal("quickLaunch.packages", QuickLaunchAppSettingsStorage.PackagesKey);
        Assert.Equal("quickLaunch.favorites", QuickLaunchAppSettingsStorage.FavoritesKey);
        Assert.NotEqual(QuickLaunchAppSettingsStorage.PackagesKey, AppUsageHistory.StorageKey);
    }

    // App usage history

    [Fact]
    public void UsageHistory_PutsTheLastLaunchFirstWithoutDuplicates()
    {
        var history = AppUsageHistory.Record([], "com.whatsapp");
        history = AppUsageHistory.Record(history, "de.radio.android");
        history = AppUsageHistory.Record(history, "com.whatsapp");

        Assert.Equal(["com.whatsapp", "de.radio.android"], history);
    }

    [Fact]
    public void UsageHistory_RemembersAtMostTheLimit()
    {
        IReadOnlyList<string> history = [];
        for (var i = 0; i < AppUsageHistory.MaxEntries + 5; i++)
        {
            history = AppUsageHistory.Record(history, $"com.example.app{i}");
        }

        Assert.Equal(AppUsageHistory.MaxEntries, history.Count);
        Assert.Equal($"com.example.app{AppUsageHistory.MaxEntries + 4}", history[0]);
    }

    [Fact]
    public void UsageHistory_SelectsTheMostRecentApprovedAppsOnly()
    {
        string[] history = ["com.gone.app", "e.five", "e.four", "e.three", "e.two", "e.one"];

        var recent = AppUsageHistory.SelectRecent(history, ["e.one", "e.two", "e.three", "e.four", "e.five"], 4);

        Assert.Equal(["e.five", "e.four", "e.three", "e.two"], recent);
    }

    [Fact]
    public void Resolve_KeepsTheConfiguredOrderAndMarksUninstalledApps()
    {
        var entries = QuickLaunchEntry.Resolve(["com.gone.app", "com.whatsapp", "com.whatsapp", "com.sec.android.app.camera"], [Camera, WhatsApp]);

        Assert.Equal(["com.gone.app", "com.whatsapp", "com.sec.android.app.camera"], entries.Select(e => e.PackageName));
        Assert.False(entries[0].IsInstalled);
        Assert.Same(WhatsApp, entries[1].App);
    }

    // Launching

    [Fact]
    public void Launch_StartsAnInstalledAppDirectly()
    {
        var platform = new FakeExternalAppPlatform("com.whatsapp");
        var launcher = CreateLauncher(platform, new FakeKioskService());

        Assert.Equal(ExternalAppLaunchResult.Launched, launcher.Launch("com.whatsapp"));
        Assert.Equal(["com.whatsapp"], platform.Launched);
    }

    [Fact]
    public void Launch_ReportsAnUninstalledApp()
    {
        var platform = new FakeExternalAppPlatform();

        Assert.Equal(ExternalAppLaunchResult.NotInstalled, CreateLauncher(platform, new FakeKioskService()).Launch("com.whatsapp"));
        Assert.Empty(platform.Launched);
    }

    [Fact]
    public void Launch_EndsScreenPinningFirst()
    {
        var platform = new FakeKioskPlatform { LockState = KioskLockState.Pinned };
        var kiosk = new KioskService(new FakeSettingsService(), platform, NullLogger<KioskService>.Instance);
        var apps = new FakeExternalAppPlatform("com.whatsapp");

        var result = CreateLauncher(apps, kiosk).Launch("com.whatsapp");

        Assert.Equal(ExternalAppLaunchResult.Launched, result);
        Assert.Equal(1, platform.StopCalls);
        Assert.Equal(["com.whatsapp"], apps.Launched);
    }

    [Fact]
    public void Launch_IsBlockedWhileThePinningCannotBeEnded()
    {
        // The fake kiosk service keeps the pinning, like a pinning started from the system overview.
        var pinned = new FakeKioskService { LockState = KioskLockState.Pinned };
        var apps = new FakeExternalAppPlatform("com.whatsapp");

        Assert.Equal(ExternalAppLaunchResult.BlockedByScreenPinning, CreateLauncher(apps, pinned).Launch("com.whatsapp"));
        Assert.Empty(apps.Launched);
    }

    [Fact]
    public void Launch_InLockTaskMode_StartsOnlyPermittedApps()
    {
        var locked = new FakeKioskService { LockState = KioskLockState.Locked };
        var apps = new FakeExternalAppPlatform("com.whatsapp", "de.radio.android") { PermittedInLockTask = { "com.whatsapp" } };
        var launcher = CreateLauncher(apps, locked);

        Assert.Equal(ExternalAppLaunchResult.Launched, launcher.Launch("com.whatsapp"));
        Assert.Equal(ExternalAppLaunchResult.BlockedByScreenPinning, launcher.Launch("de.radio.android"));
        Assert.Equal(KioskLockState.Locked, locked.LockState);
    }

    [Fact]
    public void Launch_ReportsAFailureInsteadOfThrowing()
    {
        var apps = new FakeExternalAppPlatform("com.whatsapp") { Failure = new InvalidOperationException("boom") };

        Assert.Equal(ExternalAppLaunchResult.Failed, CreateLauncher(apps, new FakeKioskService()).Launch("com.whatsapp"));
    }

    // Start page tiles and app drawer

    [Fact]
    public async Task Dashboard_WithoutChosenApps_HidesTheSection()
    {
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.IsAvailable);
        Assert.False(vm.ShowTiles);
        Assert.False(vm.ShowDrawerButton);
        Assert.Empty(vm.Rows);
    }

    [Fact]
    public async Task Dashboard_ShowsInstalledAppsInTheChosenOrderAndLeavesOutUninstalledOnes()
    {
        _quickLaunch.Save(["com.sec.android.app.camera", "com.gone.app", "com.whatsapp"]);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsAvailable);
        Assert.True(vm.ShowTiles);
        Assert.True(vm.ShowDrawerButton);
        Assert.Equal(["Kamera", "WhatsApp"], vm.Apps.Select(a => a.Name));
        var row = Assert.Single(vm.Rows);
        Assert.Equal(["Kamera", "WhatsApp"], row.Apps.Select(a => a.Name));
        Assert.Equal(4, row.Columns);
        Assert.True(vm.Apps[1].HasIcon);
        Assert.Equal("K", vm.Apps[0].Initial);
        Assert.Equal("WhatsApp öffnen", vm.Apps[1].AccessibleName);
    }

    [Fact]
    public async Task Dashboard_ShowsEveryFavoriteInAsManyRowsAsNeeded()
    {
        _settings.Save(_settings.Current with { TextScale = TextScale.ExtraLarge });
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName, Gallery.PackageName, Phone.PackageName, Radio.PackageName]);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(5, vm.Rows.Sum(r => r.Apps.Count));
        Assert.Equal(3, vm.Rows.Count);
        Assert.Equal(5, vm.DrawerRows.Sum(r => r.Apps.Count));
        Assert.True(vm.ShowDrawerButton);
    }

    [Fact]
    public async Task Dashboard_ShowsOnlyTheFavoritesButEveryApprovedAppInTheDrawerFromAToZ()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Radio.PackageName, Camera.PackageName, Gallery.PackageName], [WhatsApp.PackageName, Camera.PackageName]);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["WhatsApp", "Kamera"], vm.Rows.SelectMany(r => r.Apps).Select(a => a.Name));
        Assert.Equal(["Galerie", "Kamera", "radio.de", "WhatsApp"], vm.DrawerRows.SelectMany(r => r.Apps).Select(a => a.Name));
        Assert.DoesNotContain(vm.DrawerRows.SelectMany(r => r.Apps), a => a.PackageName == Phone.PackageName);
        Assert.True(vm.ShowDrawerButton);
    }

    [Fact]
    public async Task Dashboard_WithoutFavorites_HidesTheTilesButKeepsAllApps()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName], []);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsSectionVisible);
        Assert.False(vm.ShowTiles);
        Assert.Empty(vm.Rows);
        Assert.True(vm.ShowDrawerButton);
        Assert.Equal(2, vm.DrawerRows.Sum(r => r.Apps.Count));
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 5)]
    [InlineData(TextScale.Small, 5)]
    [InlineData(TextScale.Normal, 4)]
    [InlineData(TextScale.Large, 3)]
    [InlineData(TextScale.ExtraLarge, 2)]
    public async Task Dashboard_UsesTheSameColumnsAsTheContactsForEveryTextSize(TextScale scale, int columns)
    {
        _settings.Save(_settings.Current with { TextScale = scale });
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName, Gallery.PackageName]);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(ResponsiveGridColumns.Contacts.GetColumns(scale), columns);
        Assert.Equal(columns, ResponsiveGridColumns.Apps.GetColumns(scale));
        await vm.Apps[0].OpenCommand.ExecuteAsync(null);
        Assert.All(vm.Rows.Concat(vm.DrawerRows).Concat(vm.RecentRows), row => Assert.Equal(columns, row.Columns));
        Assert.Equal(Math.Ceiling(3d / columns), vm.Rows.Count);
    }

    [Fact]
    public async Task Dashboard_FollowsALaterTextSizeChange()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName, Gallery.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.Activate();
        Assert.Single(vm.Rows);

        _settings.Save(_settings.Current with { TextScale = TextScale.ExtraLarge });

        Assert.Equal(2, vm.Rows.Count);
        Assert.All(vm.Rows, row => Assert.Equal(2, row.Columns));
        vm.Deactivate();
    }

    [Fact]
    public async Task Dashboard_WithoutChosenApps_HidesTheSectionForEveryoneButAnUnlockedAdmin()
    {
        _session.IsAdminUnlocked = false;
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.False(vm.IsSectionVisible);
        Assert.False(vm.ShowSetupHint);

        _session.IsAdminUnlocked = true;
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.ShowSetupHint);
        Assert.True(vm.IsSectionVisible);
        Assert.False(vm.IsAvailable);
        Assert.False(vm.ShowTiles);
    }

    [Fact]
    public async Task Dashboard_SetupHint_OpensTheQuickLaunchSettingsAndGoesAwayOnceAppsAreChosen()
    {
        _session.IsAdminUnlocked = true;
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.OpenSettingsCommand.ExecuteAsync(null);
        _quickLaunch.Save([WhatsApp.PackageName]);
        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal([Routes.SettingsQuickLaunch], _navigation.Visited);
        Assert.False(vm.ShowSetupHint);
        Assert.True(vm.IsSectionVisible);
        Assert.True(vm.ShowTiles);
    }

    [Fact]
    public async Task Dashboard_TappingATile_OpensTheChosenApp()
    {
        _quickLaunch.Save([Camera.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Rows[0].Apps[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal([Camera.PackageName], _launcher.Launched);
    }

    [Fact]
    public async Task Dashboard_InTheSimpleView_ShowsOnlyTheDrawerButton()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _settings.Save(_settings.Current with { SimpleView = true });
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsSimpleView);
        Assert.False(vm.ShowTiles);
        Assert.True(vm.ShowDrawerButton);
    }

    [Fact]
    public async Task Dashboard_AsTheHomeApp_AlwaysOffersTheDrawer()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _kiosk.IsDefaultHomeApp = true;
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsHomeApp);
        Assert.True(vm.IsSectionVisible);
        Assert.True(vm.ShowTiles);
        Assert.True(vm.ShowDrawerButton);
    }

    [Fact]
    public async Task Swipe_ToTheLeftOpensTheDrawerAndToTheRightClosesIt()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.HandleSwipe(HorizontalSwipeDirection.Right);
        Assert.False(vm.IsDrawerOpen);

        vm.HandleSwipe(HorizontalSwipeDirection.Left);
        Assert.True(vm.IsDrawerOpen);

        vm.HandleSwipe(HorizontalSwipeDirection.Left);
        Assert.True(vm.IsDrawerOpen);

        vm.HandleSwipe(HorizontalSwipeDirection.Right);
        Assert.False(vm.IsDrawerOpen);
    }

    [Fact]
    public void Swipe_ToTheLeftOpensNothingWhenNoAppIsOffered()
    {
        var vm = CreateDashboard();

        vm.HandleSwipe(HorizontalSwipeDirection.Left);

        Assert.False(vm.IsDrawerOpen);
    }

    [Fact]
    public async Task Drawer_SearchFiltersLiveByNameAndCanBeCleared()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName, Gallery.PackageName, Radio.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        await vm.Apps[0].OpenCommand.ExecuteAsync(null);
        vm.OpenDrawerCommand.Execute(null);
        Assert.True(vm.ShowRecentApps);

        vm.DrawerSearchText = "KA";
        Assert.Equal(["Kamera"], vm.DrawerRows.SelectMany(r => r.Apps).Select(a => a.Name));
        Assert.True(vm.HasDrawerSearch);
        Assert.False(vm.ShowRecentApps);

        vm.DrawerSearchText = "a";
        Assert.Equal(["Galerie", "Kamera", "radio.de", "WhatsApp"], vm.DrawerRows.SelectMany(r => r.Apps).Select(a => a.Name));

        vm.DrawerSearchText = "xyz";
        Assert.Empty(vm.DrawerRows);
        Assert.True(vm.HasNoDrawerMatches);

        vm.ClearDrawerSearchCommand.Execute(null);
        Assert.Equal(string.Empty, vm.DrawerSearchText);
        Assert.False(vm.HasNoDrawerMatches);
        Assert.Equal(4, vm.DrawerRows.Sum(r => r.Apps.Count));
        Assert.True(vm.ShowRecentApps);
    }

    [Fact]
    public async Task Drawer_OpensWithAnEmptySearch()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.OpenDrawerCommand.Execute(null);
        vm.DrawerSearchText = "kam";

        vm.CloseDrawerCommand.Execute(null);
        vm.OpenDrawerCommand.Execute(null);

        Assert.False(vm.HasDrawerSearch);
        Assert.Equal(2, vm.DrawerRows.Sum(r => r.Apps.Count));
    }

    [Fact]
    public async Task Drawer_RecentRow_ShowsTheLastFourLaunchedApprovedAppsMostRecentFirst()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName, Gallery.PackageName, Phone.PackageName, Radio.PackageName]);
        _usageHistory.RecordLaunch("com.unapproved.app");
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.False(vm.ShowRecentApps);

        foreach (var name in new[] { "WhatsApp", "Kamera", "Galerie", "Telefon", "radio.de", "Kamera" })
        {
            vm.OpenDrawerCommand.Execute(null);
            await vm.Apps.Single(a => a.Name == name).OpenCommand.ExecuteAsync(null);
        }

        Assert.Equal(["Kamera", "radio.de", "Telefon", "Galerie"], vm.RecentRows.SelectMany(r => r.Apps).Select(a => a.Name));
        Assert.Equal(DashboardAppsViewModel.RecentAppCount, vm.RecentRows.Sum(r => r.Apps.Count));
        Assert.True(vm.ShowRecentApps);
    }

    [Fact]
    public async Task Drawer_RecentRow_LeavesOutAppsNoLongerApproved()
    {
        _usageHistory.RecordLaunch(Radio.PackageName);
        _usageHistory.RecordLaunch(WhatsApp.PackageName);
        _quickLaunch.Save([Radio.PackageName]);
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["radio.de"], vm.RecentRows.SelectMany(r => r.Apps).Select(a => a.Name));
    }

    [Fact]
    public async Task Launch_ThatFails_IsNotRecordedAsRecent()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _launcher.Result = ExternalAppLaunchResult.Failed;
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Apps[0].OpenCommand.ExecuteAsync(null);

        Assert.Empty(_usageHistory.RecentPackageNames);
        Assert.False(vm.ShowRecentApps);
    }

    [Fact]
    public async Task Drawer_OpensAndClosesAndClosesAfterALaunch()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.OpenDrawerCommand.Execute(null);
        Assert.True(vm.IsDrawerOpen);
        vm.CloseDrawerCommand.Execute(null);
        Assert.False(vm.IsDrawerOpen);

        vm.OpenDrawerCommand.Execute(null);
        await vm.Apps[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal(["com.whatsapp"], _launcher.Launched);
        Assert.False(vm.IsDrawerOpen);
        Assert.False(vm.HasNotice);
    }

    [Fact]
    public async Task Drawer_StaysClosedWithoutApps()
    {
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.OpenDrawerCommand.Execute(null);

        Assert.False(vm.IsDrawerOpen);
    }

    [Fact]
    public async Task Launch_BlockedByPinning_ShowsACalmNoticeAndKeepsTheDrawerOpen()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _launcher.Result = ExternalAppLaunchResult.BlockedByScreenPinning;
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        vm.OpenDrawerCommand.Execute(null);

        await vm.Apps[0].OpenCommand.ExecuteAsync(null);

        Assert.True(vm.IsDrawerOpen);
        Assert.Contains("angeheftet", vm.Notice);
    }

    [Fact]
    public async Task Launch_OfAnAppUninstalledMeanwhile_ReloadsAndExplains()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName]);
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);
        _catalog.Remove(WhatsApp.PackageName);
        _launcher.Result = ExternalAppLaunchResult.NotInstalled;

        await vm.Apps[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal(["Kamera"], vm.Apps.Select(a => a.Name));
        Assert.Contains("nicht mehr", vm.Notice);
    }

    [Fact]
    public async Task Launch_Failure_ShowsANotice()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _launcher.Result = ExternalAppLaunchResult.Failed;
        var vm = CreateDashboard();
        await vm.LoadCommand.ExecuteAsync(null);

        await vm.Apps[0].OpenCommand.ExecuteAsync(null);

        Assert.True(vm.HasNotice);
        Assert.False(vm.HasError);
    }

    [Fact]
    public async Task Dashboard_CatalogFailure_ShowsTheGenericError()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        _catalog.Failure = new InvalidOperationException("package manager gone");
        var vm = CreateDashboard();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.HasError);
    }

    // Admin settings

    [Fact]
    public async Task Settings_ListAllInstalledAppsAndTheChoiceInItsOrder()
    {
        _quickLaunch.Save([Radio.PackageName, "com.gone.app", WhatsApp.PackageName]);
        var vm = CreateSettings();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Equal(5, vm.Options.Count);
        Assert.Equal(["radio.de", "com.gone.app", "WhatsApp"], vm.SelectedApps.Select(a => a.Name));
        Assert.True(vm.SelectedApps[1].IsMissing);
        Assert.False(vm.SelectedApps[0].CanMoveUp);
        Assert.True(vm.SelectedApps[0].CanMoveDown);
        Assert.False(vm.SelectedApps[2].CanMoveDown);
        Assert.True(vm.Options.Single(o => o.PackageName == WhatsApp.PackageName).IsSelected);
    }

    [Fact]
    public async Task Settings_ToggleAddsAtTheEndAndRemoves()
    {
        _quickLaunch.Save([WhatsApp.PackageName]);
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.Options.Single(o => o.PackageName == Camera.PackageName).IsSelected = true;
        Assert.Equal([WhatsApp.PackageName, Camera.PackageName], _quickLaunch.PackageNames);

        vm.Options.Single(o => o.PackageName == WhatsApp.PackageName).IsSelected = false;
        Assert.Equal([Camera.PackageName], _quickLaunch.PackageNames);
        Assert.Equal(["Kamera"], vm.SelectedApps.Select(a => a.Name));
        Assert.False(vm.HasNoSelection);
    }

    [Fact]
    public async Task Settings_FavoriteSwitch_PersistsTheStartPageAppsSeparately()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName], [WhatsApp.PackageName]);
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.SelectedApps[0].IsFavorite);
        Assert.False(vm.SelectedApps[1].IsFavorite);
        Assert.Equal(1, _quickLaunch.SaveCount);

        vm.SelectedApps[1].IsFavorite = true;
        Assert.Equal([WhatsApp.PackageName, Camera.PackageName], _quickLaunch.FavoritePackageNames);

        vm.SelectedApps[0].IsFavorite = false;
        vm.SelectedApps[1].IsFavorite = false;
        Assert.Empty(_quickLaunch.FavoritePackageNames);
        Assert.Equal([WhatsApp.PackageName, Camera.PackageName], _quickLaunch.PackageNames);
        Assert.True(vm.HasNoFavorites);
        Assert.Equal("Kamera auf der Startseite anzeigen", vm.SelectedApps[1].FavoriteDescription);
    }

    [Fact]
    public async Task Settings_NewlyApprovedApp_StartsAsFavoriteAndKeepsTheOthers()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName], [Camera.PackageName]);
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.Options.Single(o => o.PackageName == Radio.PackageName).IsSelected = true;

        Assert.Equal([WhatsApp.PackageName, Camera.PackageName, Radio.PackageName], _quickLaunch.PackageNames);
        Assert.Equal([Camera.PackageName, Radio.PackageName], _quickLaunch.FavoritePackageNames);
    }

    [Fact]
    public async Task Settings_MoveUpAndDownPersistTheExactOrder()
    {
        _quickLaunch.Save([WhatsApp.PackageName, Camera.PackageName, Radio.PackageName]);
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.SelectedApps[2].MoveUpCommand.Execute(null);
        Assert.Equal([WhatsApp.PackageName, Radio.PackageName, Camera.PackageName], _quickLaunch.PackageNames);

        vm.SelectedApps[0].MoveDownCommand.Execute(null);
        Assert.Equal([Radio.PackageName, WhatsApp.PackageName, Camera.PackageName], _quickLaunch.PackageNames);

        var saves = _quickLaunch.SaveCount;
        vm.SelectedApps[0].MoveUpCommand.Execute(null);
        Assert.Equal(saves, _quickLaunch.SaveCount);
        Assert.False(vm.SelectedApps[0].CanMoveUp);
        Assert.True(vm.SelectedApps[1].CanMoveUp);
    }

    [Fact]
    public async Task Settings_RemoveDropsAnUninstalledApp()
    {
        _quickLaunch.Save(["com.gone.app", WhatsApp.PackageName]);
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.SelectedApps[0].RemoveCommand.Execute(null);

        Assert.Equal([WhatsApp.PackageName], _quickLaunch.PackageNames);
    }

    [Fact]
    public async Task Settings_SearchFiltersByNameOrPackage()
    {
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);

        vm.SearchText = "kam";
        Assert.Equal(["Kamera"], vm.Options.Select(o => o.Name));

        vm.SearchText = "whatsapp";
        Assert.Equal(["WhatsApp"], vm.Options.Select(o => o.Name));

        vm.SearchText = "xyz";
        Assert.Empty(vm.Options);
        Assert.True(vm.HasNoMatches);

        vm.SearchText = string.Empty;
        Assert.Equal(5, vm.Options.Count);
    }

    [Fact]
    public async Task Settings_ShowTheSearchOnlyForManyApps()
    {
        var few = CreateSettings();
        await few.LoadCommand.ExecuteAsync(null);
        Assert.False(few.IsSearchVisible);

        var many = new FakeInstalledAppCatalog(Enumerable.Range(1, QuickLaunchSettingsViewModel.SearchThreshold + 1)
            .Select(i => new InstalledAppInfo($"com.example.app{i}", $"App {i}")).ToArray());
        var vm = new QuickLaunchSettingsViewModel(_quickLaunch, many, _policy, _badges, _session, NullLogger<QuickLaunchSettingsViewModel>.Instance);
        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.IsSearchVisible);
    }

    [Fact]
    public async Task Settings_WhileTheAppsAreRead_ShowTheLoadingStateAndHideTheEmptyHints()
    {
        var gate = new TaskCompletionSource();
        _catalog.Gate = gate.Task;
        var vm = CreateSettings();
        var loadingChanges = new List<bool>();
        vm.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(vm.IsLoading))
            {
                loadingChanges.Add(vm.IsLoading);
            }
        };

        var load = vm.LoadCommand.ExecuteAsync(null);

        Assert.False(load.IsCompleted);
        Assert.True(vm.IsLoading);
        Assert.True(vm.HasNoSelection);
        Assert.False(vm.ShowsNoSelection);
        Assert.False(vm.ShowsApps);

        gate.SetResult();
        await load;

        Assert.False(vm.IsLoading);
        Assert.Equal([true, false], loadingChanges);
        Assert.Equal(5, vm.Options.Count);
        Assert.True(vm.ShowsApps);
        Assert.True(vm.ShowsNoSelection);
    }

    [Fact]
    public async Task Settings_WhenReadingTheAppsFails_EndTheLoadingStateAndShowTheError()
    {
        _catalog.Failure = new InvalidOperationException("catalog unavailable");
        var vm = CreateSettings();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.False(vm.IsLoading);
        Assert.True(vm.HasError);
    }

    [Fact]
    public async Task Settings_AfterLoading_ShowTheInstalledAppsCardOnlyWithEntries()
    {
        var vm = CreateSettings();
        Assert.False(vm.HasApps);

        await vm.LoadCommand.ExecuteAsync(null);
        Assert.True(vm.ShowsApps);

        vm.SearchText = "no such app";
        Assert.False(vm.HasApps);
        Assert.False(vm.ShowsApps);
        Assert.True(vm.ShowsNoMatches);
    }

    [Fact]
    public async Task Settings_WhileLocked_NeitherLoadNorSave()
    {
        _session.IsAdminUnlocked = false;
        var vm = CreateSettings();

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.Empty(vm.Options);
        Assert.Equal(0, _quickLaunch.SaveCount);
    }

    [Fact]
    public async Task Settings_LockedAfterLoading_RefuseToSave()
    {
        var vm = CreateSettings();
        await vm.LoadCommand.ExecuteAsync(null);
        _session.IsAdminUnlocked = false;

        vm.Options[0].IsSelected = true;

        Assert.Equal(0, _quickLaunch.SaveCount);
    }

    [Fact]
    public async Task Settings_OnAnUnsupportedPlatform_ExplainWhy()
    {
        var vm = new QuickLaunchSettingsViewModel(_quickLaunch, new UnsupportedInstalledAppCatalog(), _policy, _badges, _session, NullLogger<QuickLaunchSettingsViewModel>.Instance);

        await vm.LoadCommand.ExecuteAsync(null);

        Assert.True(vm.IsUnsupported);
        Assert.False(vm.HasNoApps);
    }

    [Fact]
    public void Settings_AreAProtectedAdminRoute()
    {
        Assert.True(AdminRoutes.Contains(Routes.QuickLaunchSettings));
        Assert.True(AdminRoutes.RequiresAdmin("//SettingsPage/QuickLaunchSettingsPage"));
    }

    // Markup

    [Fact]
    public void MainPage_ShowsTheAppTilesInUniformColumnGridsLikeTheContactsAndADrawerButton()
    {
        var page = Load("Views", "MainPage.xaml");

        var section = Named(page, "AppsSection");
        Assert.Equal("{Binding Apps.IsSectionVisible}", (string?)section.Attribute("IsVisible"));
        var grid = Named(page, "AppsGrid");
        Assert.Equal("{Binding Apps.Rows}", (string?)grid.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{Binding Apps.ShowTiles}", (string?)grid.Attribute("IsVisible"));
        Assert.Equal("{StaticResource AppRowTemplate}", (string?)grid.Attribute("BindableLayout.ItemTemplate"));
        var template = page.Descendants().Single(e => e.Name.LocalName == "DataTemplate" && (string?)e.Attribute(X + "Key") == "AppRowTemplate");
        var row = Assert.Single(template.Descendants(), e => e.Name.LocalName == "UniformColumnGrid");
        Assert.Equal("{Binding Columns}", (string?)row.Attribute("ColumnCount"));
        Assert.Equal("{Binding Apps}", (string?)row.Attribute("BindableLayout.ItemsSource"));
        Assert.Single(row.Descendants(), e => e.Name.LocalName == "AppWidgetTile");
        Assert.DoesNotContain(row.Descendants(), e => (string?)e.Attribute("Grid.Column") is not null);
        var hint = Named(page, "AppsSetupHint");
        Assert.Equal("{Binding Apps.ShowSetupHint}", (string?)hint.Attribute("IsVisible"));
        Assert.Contains(hint.Descendants(), e => e.Name.LocalName == "Button" && (string?)e.Attribute("Command") == "{Binding Apps.OpenSettingsCommand}");
        var button = Named(page, "AppsDrawerButton");
        Assert.Equal("{Binding Apps.OpenDrawerCommand}", (string?)button.Attribute("Command"));
        Assert.Equal("{Binding Apps.ShowDrawerButton}", (string?)button.Attribute("IsVisible"));
        Assert.Same(section, button.Parent);
        Assert.Contains(grid, button.ElementsBeforeSelf());
    }

    [Fact]
    public void MainPage_AllAppsIsAPlainTextButtonAsTheFallbackToTheSwipe()
    {
        var page = Load("Views", "MainPage.xaml");

        var button = Named(page, "AppsDrawerButton");
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsAllApps}", (string?)button.Attribute("Text"));
        Assert.Equal("{StaticResource DashboardTextButton}", (string?)button.Attribute("Style"));
        Assert.DoesNotContain(page.Descendants(), e => e.Name.LocalName == "FloatingActionButton");

        var styles = Load("Styles", "Styles.xaml");
        var style = styles.Elements().Single(e => (string?)e.Attribute(X + "Key") == "DashboardTextButton");
        Assert.Equal("{StaticResource SecondaryButton}", (string?)style.Attribute("BasedOn"));
        string? Setter(string property) => (string?)style.Elements().SingleOrDefault(s => (string?)s.Attribute("Property") == property)?.Attribute("Value");
        Assert.Equal("0", Setter("BorderWidth"));
        Assert.Null(Setter("BackgroundColor"));
        Assert.Null(Setter("MinimumHeightRequest"));
    }

    [Fact]
    public void MainPage_AppDrawerCoversTheWholePageWithSearchRecentAndAllApps()
    {
        var page = Load("Views", "MainPage.xaml");

        var drawer = Named(page, "AppDrawer");
        // The page shows and hides the drawer itself, so it can be visible while it slides in with the finger (issue #156).
        Assert.Equal("False", (string?)drawer.Attribute("IsVisible"));
        Assert.Null(drawer.Attribute("Grid.RowSpan"));
        Assert.Equal("{DynamicResource PageBackground}", (string?)drawer.Attribute("BackgroundColor"));
        Assert.DoesNotContain(drawer.DescendantsAndSelf(), e => e.Attribute("MaximumHeightRequest") is not null);
        Assert.DoesNotContain(drawer.DescendantsAndSelf(), e => (string?)e.Attribute("VerticalOptions") == "End");

        var close = Named(page, "AppDrawerBackButton");
        Assert.Equal("{Binding Apps.CloseDrawerCommand}", (string?)close.Attribute("Command"));
        var entry = Named(page, "AppDrawerSearchEntry");
        Assert.Equal("{Binding Apps.DrawerSearchText}", (string?)entry.Attribute("Text"));
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsSearchPlaceholder}", (string?)entry.Attribute("Placeholder"));
        var search = Named(page, "AppDrawerSearch");
        Assert.Contains(search.Descendants(), e => (string?)e.Attribute("Text") == "{x:Static res:Icons.Search}");
        Assert.Contains(search.Descendants(), e => (string?)e.Attribute("Command") == "{Binding Apps.ClearDrawerSearchCommand}");

        var recent = Named(page, "AppDrawerRecent");
        Assert.Equal("{Binding Apps.ShowRecentApps}", (string?)recent.Attribute("IsVisible"));
        Assert.Equal("{Binding Apps.RecentRows}", (string?)Named(page, "AppDrawerRecentGrid").Attribute("BindableLayout.ItemsSource"));
        var drawerGrid = Named(page, "AppDrawerGrid");
        Assert.Equal("{Binding Apps.DrawerRows}", (string?)drawerGrid.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{StaticResource AppRowTemplate}", (string?)drawerGrid.Attribute("BindableLayout.ItemTemplate"));

        // Header with the back button, then the search bar, then "Zuletzt genutzt", then every app.
        var order = drawer.Descendants().Where(e => (string?)e.Attribute(X + "Name") is "AppDrawerBackButton" or "AppDrawerSearch" or "AppDrawerRecent" or "AppDrawerGrid")
            .Select(e => (string?)e.Attribute(X + "Name"));
        Assert.Equal(["AppDrawerBackButton", "AppDrawerSearch", "AppDrawerRecent", "AppDrawerGrid"], order);
        Assert.Equal("{x:Static strings:AppResources.DashboardAppsAllApps}", (string?)drawer.Descendants().First(e => e.Name.LocalName == "Label").Attribute("Text"));
    }

    [Fact]
    public void MainPage_BackClosesTheAppDrawer()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Views/MainPage.xaml.cs"));

        Assert.Contains("_viewModel.Apps.CloseDrawerCommand.Execute(null)", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Startup_RegistersTheAppUsageHistory()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Contains("AddSingleton<IAppUsageHistoryService, PreferencesAppUsageHistoryService>()", code, StringComparison.Ordinal);
    }

    [Fact]
    public void AppTile_HasATouchTargetOfAtLeast56DpAndANameCutWithAnEllipsisAtTheColumnWidth()
    {
        var tile = Load("Controls", "AppWidgetTile.xaml");

        var stack = tile.Descendants().Single(e => e.Name.LocalName == "VerticalStackLayout" && (string?)e.Attribute("MinimumHeightRequest") is not null);
        Assert.Equal("{StaticResource ButtonMinHeight}", (string?)stack.Attribute("MinimumHeightRequest"));
        Assert.Equal("{Binding AccessibleName}", (string?)stack.Attribute("SemanticProperties.Description"));
        Assert.Contains(stack.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer" && (string?)e.Attribute("Command") == "{Binding OpenCommand}");
        Assert.Contains(tile.Descendants(), e => e.Name.LocalName == "Image");
        var name = Assert.Single(tile.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Name, Converter={StaticResource TileLabelText}}");
        Assert.Equal("TailTruncation", (string?)name.Attribute("LineBreakMode"));
        Assert.Equal("1", (string?)name.Attribute("MaxLines"));
        Assert.Equal("Fill", (string?)name.Attribute("HorizontalOptions"));
    }

    [Fact]
    public void AppTile_SizesItsIconFromTheColumnWidthLikeTheContactAvatars()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind/Controls/AppWidgetTile.xaml.cs"));

        Assert.Contains("_size.TryUpdate(Width, out var size)", code, StringComparison.Ordinal);
        Assert.Contains("IconArea.WidthRequest", code, StringComparison.Ordinal);
        Assert.Contains(Load("Controls", "AppWidgetTile.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "IconArea");
    }

    [Fact]
    public void SettingsPage_UsesTheFixedSettingsSizesAndCompactActionButtons()
    {
        var page = Load("Views", "QuickLaunchSettingsPage.xaml");

        Assert.Contains(page.Descendants(), e => e.Name.LocalName == "SettingsSizes");
        var actions = page.Descendants().Where(e => e.Name.LocalName == "Button"
            && ((string?)e.Attribute("Command") is "{Binding MoveUpCommand}" or "{Binding MoveDownCommand}" or "{Binding RemoveCommand}")).ToList();
        Assert.Equal(3, actions.Count);
        Assert.All(actions, b => Assert.Equal("{StaticResource CompactIconButton}", (string?)b.Attribute("Style")));

        // The compact style drops the frame but keeps the 48 dp touch target (issue #118).
        var styles = Load("Styles", "Styles.xaml");
        var compact = Assert.Single(styles.Elements(), e => (string?)e.Attribute(X + "Key") == "CompactIconButton");
        Assert.Equal("0", (string?)compact.Elements().Single(s => (string?)s.Attribute("Property") == "BorderWidth").Attribute("Value"));
        Assert.Equal("{StaticResource WidgetOverlayTouchSize}", (string?)compact.Elements().Single(s => (string?)s.Attribute("Property") == "MinimumHeightRequest").Attribute("Value"));

        var favorite = Assert.Single(page.Descendants(), e => e.Name.LocalName == "Switch" && (string?)e.Attribute("IsToggled") == "{Binding IsFavorite, Mode=TwoWay}");
        Assert.Equal("{Binding FavoriteDescription}", (string?)favorite.Attribute("SemanticProperties.Description"));
        Assert.Contains(favorite.Parent!.Elements(), e => (string?)e.Attribute("Text") == "{x:Static strings:AppResources.QuickLaunchSettingsFavoriteToggle}");
    }

    [Fact]
    public void SettingsPage_PutsEachApprovedAppInItsOwnCard()
    {
        var page = Load("Views", "QuickLaunchSettingsPage.xaml");
        var selected = Named(page, "SelectedApps");
        var template = Assert.Single(selected.Descendants(), e => e.Name.LocalName == "DataTemplate");

        var card = Assert.Single(template.Elements());
        Assert.Equal("Border", card.Name.LocalName);
        Assert.Equal("{StaticResource ListItemBorder}", (string?)card.Attribute("Style"));
        Assert.Contains(card.Descendants(), e => (string?)e.Attribute("IsToggled") == "{Binding IsFavorite, Mode=TwoWay}");
        Assert.Contains(card.Descendants(), e => (string?)e.Attribute("Command") == "{Binding RemoveCommand}");
    }

    [Fact]
    public void SettingsPage_ShowsASpinnerWithTextWhileTheAppsLoad()
    {
        var page = Load("Views", "QuickLaunchSettingsPage.xaml");
        var loading = Named(page, "SelectedLoading");

        Assert.Equal("{Binding IsLoading}", (string?)loading.Attribute("IsVisible"));
        var spinner = Assert.Single(loading.Elements(), e => e.Name.LocalName == "ActivityIndicator");
        Assert.Equal("{Binding IsLoading}", (string?)spinner.Attribute("IsRunning"));
        Assert.Contains(loading.Elements(), e => (string?)e.Attribute("Text") == "{x:Static strings:AppResources.QuickLaunchSettingsLoading}");
        Assert.Equal("Apps werden geladen…", AppResources.QuickLaunchSettingsLoading);

        // The empty hints and the installed apps card stay hidden while loading.
        Assert.Contains(page.Descendants(), e => (string?)e.Attribute("IsVisible") == "{Binding ShowsNoSelection}");
        Assert.Equal("{Binding ShowsApps}", (string?)Named(page, "AppOptionsCard").Attribute("IsVisible"));
    }

    [Fact]
    public void Manifest_QueriesLauncherAppsWithoutQueryAllPackages()
    {
        var manifest = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!;
        XNamespace android = "http://schemas.android.com/apk/res/android";

        var intents = manifest.Elements("queries").Elements("intent");
        Assert.Contains(intents, i =>
            i.Elements("action").Any(a => (string?)a.Attribute(android + "name") == "android.intent.action.MAIN")
            && i.Elements("category").Any(c => (string?)c.Attribute(android + "name") == "android.intent.category.LAUNCHER"));
        Assert.DoesNotContain(manifest.Elements("uses-permission"), p => (string?)p.Attribute(android + "name") == "android.permission.QUERY_ALL_PACKAGES");
    }

    private static XElement Load(string folder, string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(folder, file)).Root!;

    private static XElement Named(XElement root, string name) =>
        root.Descendants().Single(e => (string?)e.Attribute(X + "Name") == name);

    private static ExternalAppLauncher CreateLauncher(IExternalAppPlatform platform, IKioskService kiosk) =>
        new(platform, kiosk, NullLogger<ExternalAppLauncher>.Instance);

    private DashboardAppsViewModel CreateDashboard() =>
        new(_quickLaunch, _settings, _catalog, _launcher, _usageHistory, _kiosk, _policy, _navigation, _session, new InlineUiDispatcher(), _badges, NullLogger<DashboardAppsViewModel>.Instance);

    private QuickLaunchSettingsViewModel CreateSettings() =>
        new(_quickLaunch, _catalog, _policy, _badges, _session, NullLogger<QuickLaunchSettingsViewModel>.Instance);
}
