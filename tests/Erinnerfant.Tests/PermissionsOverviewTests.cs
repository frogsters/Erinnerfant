using System.Xml.Linq;
using Erinnerfant.Models.PermissionOverview;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.PermissionOverview;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// Tests of the central permissions overview (issue #124): the manifest guard, the catalog, the overview service and
/// <see cref="PermissionsSettingsViewModel"/>.
/// </summary>
public sealed class PermissionsOverviewTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Fact]
    public void ManifestGuard_EveryDeclaredPermissionIsInTheCatalogOrTheInstallTimeAllowlist()
    {
        var declared = DeclaredPermissions(XDocument.Load(ManifestPath()));

        Assert.NotEmpty(declared);
        var missing = declared.Where(p => !PermissionCatalog.IsAccountedFor(p)).ToList();
        Assert.True(missing.Count == 0, "Manifest permissions missing from the central permissions overview (#124): " + string.Join(", ", missing));
    }

    [Fact]
    public void ManifestGuard_DetectsANewPermission()
    {
        var manifest = XDocument.Load(ManifestPath());
        manifest.Root!.Add(new XElement("uses-permission", new XAttribute(AndroidNs + "name", "android.permission.CAMERA")));

        Assert.Contains("android.permission.CAMERA", DeclaredPermissions(manifest).Where(p => !PermissionCatalog.IsAccountedFor(p)));
        Assert.False(PermissionCatalog.IsAccountedFor("android.permission.CAMERA"));
    }

    [Fact]
    public void Catalog_MapsOnlyPermissionsThatAreDeclared_AndDoesNotOverlapTheAllowlist()
    {
        var declared = DeclaredPermissions(XDocument.Load(ManifestPath()))
            .Select(p => p.StartsWith(PermissionCatalog.AndroidPermissionPrefix, StringComparison.Ordinal) ? p[PermissionCatalog.AndroidPermissionPrefix.Length..] : p)
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(PermissionCatalog.CatalogedManifestPermissions, p => Assert.Contains(p, declared));
        Assert.Empty(PermissionCatalog.CatalogedManifestPermissions.Intersect(PermissionCatalog.InstallTimePermissions));
        Assert.Equal(PermissionCatalog.Entries.Count, PermissionCatalog.Entries.Select(e => e.Id).Distinct().Count());
        Assert.Equal(Enum.GetValues<AppPermissionId>().Length, PermissionCatalog.Entries.Count);
    }

    [Fact]
    public void Catalog_HasGermanTextsForEveryEntry()
    {
        foreach (var entry in PermissionCatalog.Entries)
        {
            Assert.False(string.IsNullOrWhiteSpace(AppResources.ResourceManager.GetString(entry.TitleKey)), entry.TitleKey);
            Assert.False(string.IsNullOrWhiteSpace(AppResources.ResourceManager.GetString(entry.DescriptionKey)), entry.DescriptionKey);
        }
    }

    [Fact]
    public void Catalog_CoversRuntimePermissionsAndSpecialAccess()
    {
        Assert.Equal(11, PermissionCatalog.Entries.Count(e => e.Category == AppPermissionCategory.Runtime));
        Assert.Equal(7, PermissionCatalog.Entries.Count(e => e.Category == AppPermissionCategory.SpecialAccess));
        Assert.Contains("ACCESS_FINE_LOCATION", PermissionCatalog.Get(AppPermissionId.LocationForeground).ManifestPermissions);
        Assert.Contains("BLUETOOTH", PermissionCatalog.Get(AppPermissionId.Bluetooth).ManifestPermissions);
    }

    [Fact]
    public async Task OverviewService_MarksPermissionsOfDisabledFeaturesAsInactive()
    {
        var features = new FakeFeatureFlagService();
        features.Disabled.Add(FeatureNames.VoiceInput);
        features.Disabled.Add(FeatureNames.DeviceCalendar);
        var service = CreateService(new FakePermissionPlatform(), features);

        var statuses = await service.GetStatusesAsync();

        Assert.Equal(PermissionCatalog.Entries.Count, statuses.Count);
        Assert.False(statuses.Single(s => s.Id == AppPermissionId.Microphone).IsFeatureActive);
        Assert.True(statuses.Single(s => s.Id == AppPermissionId.Microphone).IsOptional);
        Assert.False(statuses.Single(s => s.Id == AppPermissionId.Calendar).IsFeatureActive);
        Assert.True(statuses.Single(s => s.Id == AppPermissionId.Notifications).IsFeatureActive);
        // Tracking is off by default, so background location and Bluetooth are optional.
        Assert.False(statuses.Single(s => s.Id == AppPermissionId.LocationBackground).IsFeatureActive);
        Assert.False(statuses.Single(s => s.Id == AppPermissionId.HomeLauncher).IsFeatureActive);
    }

    [Fact]
    public async Task OverviewService_UnsupportedPlatformReportsUnsupported()
    {
        var service = new PermissionsOverviewService(
            new UnsupportedPermissionPlatform(), new FakeFeatureFlagService(), new FakeSettingsService(),
            new FakePlaceTrackingService(), new FakeAppSettingsLauncher(), NullLogger<PermissionsOverviewService>.Instance);

        var statuses = await service.GetStatusesAsync();

        Assert.False(service.IsSupported);
        Assert.All(statuses, s => Assert.Equal(AppPermissionGrantState.Unsupported, s.State));
        Assert.Equal(AppResources.PermissionsUnsupported, PermissionsSettingsViewModel.FormatSummary(statuses));
    }

    [Fact]
    public async Task ViewModel_GroupsEntriesAndSummarizesGrantedPermissions()
    {
        var platform = new FakePermissionPlatform();
        platform.States[AppPermissionId.Microphone] = AppPermissionGrantState.Denied;
        platform.States[AppPermissionId.LocationForeground] = AppPermissionGrantState.PartiallyGranted;
        platform.States[AppPermissionId.Bluetooth] = AppPermissionGrantState.NotRequiredOnThisVersion;
        platform.States[AppPermissionId.DefaultDialer] = AppPermissionGrantState.Unsupported;
        var vm = CreateViewModel(platform);

        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal([AppResources.PermissionsRuntimeGroup, AppResources.PermissionsSpecialGroup], vm.Groups.Select(g => g.Title));
        Assert.Equal(11, vm.Groups[0].Rows.Count);
        Assert.Equal(6, vm.Groups[1].Rows.Count);
        Assert.DoesNotContain(vm.Groups.SelectMany(g => g.Rows), r => r.Id == AppPermissionId.DefaultDialer);
        // 17 applicable entries, microphone and location missing or partial.
        Assert.Equal("15 von 17 erteilt · 2 fehlen", vm.SummaryText);

        var microphone = vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.Microphone);
        Assert.Equal(AppResources.PermissionStatusDenied, microphone.StatusText);
        Assert.True(microphone.IsMissing);
        Assert.True(microphone.ShowsAction);
        Assert.Equal(AppResources.PermissionGrantButton, microphone.ActionText);

        var location = vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.LocationForeground);
        Assert.Equal(AppResources.PermissionStatusPartial, location.StatusText);

        var notifications = vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.Notifications);
        Assert.Equal(AppResources.PermissionStatusGranted, notifications.StatusText);
        Assert.False(notifications.ShowsAction);

        var exactAlarm = vm.Groups[1].Rows.Single(r => r.Id == AppPermissionId.ExactAlarm);
        Assert.Equal(AppResources.PermissionOpenSettingsButton, exactAlarm.ActionText);
    }

    [Fact]
    public async Task ViewModel_ShowsOptionalBadgeAndHintForDisabledFeatures()
    {
        var features = new FakeFeatureFlagService();
        features.Disabled.Add(FeatureNames.VoiceInput);
        var platform = new FakePermissionPlatform();
        platform.States[AppPermissionId.Microphone] = AppPermissionGrantState.Denied;
        platform.States[AppPermissionId.NotificationListener] = AppPermissionGrantState.Denied;
        var vm = CreateViewModel(platform, features);

        await vm.RefreshCommand.ExecuteAsync(null);

        var microphone = vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.Microphone);
        Assert.Equal(AppResources.PermissionStatusOptional, microphone.StatusText);
        Assert.Equal(AppResources.PermissionFeatureInactiveHint, microphone.FeatureHint);
        Assert.True(microphone.HasFeatureHint);
        Assert.False(microphone.IsMissing);

        var listener = vm.Groups[1].Rows.Single(r => r.Id == AppPermissionId.NotificationListener);
        Assert.Equal(AppResources.PermissionStatusOptional, listener.StatusText);
        Assert.Equal(AppResources.PermissionOptionalRoleHint, listener.FeatureHint);
        Assert.DoesNotContain("fehlen", vm.SummaryText, StringComparison.Ordinal);
        Assert.StartsWith("16 von 18 erteilt", vm.SummaryText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ViewModel_ActionRequestsThePermissionAndRefreshesTheStatus()
    {
        var platform = new FakePermissionPlatform();
        platform.States[AppPermissionId.Calendar] = AppPermissionGrantState.Denied;
        var vm = CreateViewModel(platform);
        await vm.RefreshCommand.ExecuteAsync(null);
        var calendar = vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.Calendar);
        Assert.Equal(AppResources.PermissionStatusDenied, calendar.StatusText);

        platform.GrantOnRequest = true;
        await vm.RunActionCommand.ExecuteAsync(calendar);

        Assert.Equal([AppPermissionId.Calendar], platform.Requested);
        var refreshed = vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.Calendar);
        Assert.Equal(AppResources.PermissionStatusGranted, refreshed.StatusText);
        Assert.False(refreshed.ShowsAction);
        Assert.StartsWith("Alle", vm.SummaryText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ViewModel_RefreshReflectsChangesMadeInTheSystemSettings()
    {
        var platform = new FakePermissionPlatform();
        platform.States[AppPermissionId.BatteryOptimization] = AppPermissionGrantState.Denied;
        var vm = CreateViewModel(platform);
        await vm.RefreshCommand.ExecuteAsync(null);
        Assert.Equal(AppResources.PermissionStatusDenied, vm.Groups[1].Rows.Single(r => r.Id == AppPermissionId.BatteryOptimization).StatusText);

        platform.States[AppPermissionId.BatteryOptimization] = AppPermissionGrantState.Granted;
        await vm.RefreshCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.PermissionStatusGranted, vm.Groups[1].Rows.Single(r => r.Id == AppPermissionId.BatteryOptimization).StatusText);
    }

    [Fact]
    public async Task ViewModel_OpensTheAppInfoPage()
    {
        var launcher = new FakeAppSettingsLauncher();
        var vm = CreateViewModel(new FakePermissionPlatform(), launcher: launcher);

        await vm.OpenAppSettingsCommand.ExecuteAsync(null);

        Assert.Equal(1, launcher.Opened);
        Assert.False(vm.HasError);
    }

    [Fact]
    public async Task ViewModel_LockedAdminTierDoesNotRequestPermissions()
    {
        var platform = new FakePermissionPlatform();
        platform.States[AppPermissionId.SendSms] = AppPermissionGrantState.Denied;
        var session = new FakeAdminSession { IsAdminUnlocked = false };
        var vm = new PermissionsSettingsViewModel(session, CreateService(platform), NullLogger<PermissionsSettingsViewModel>.Instance);
        await vm.RefreshCommand.ExecuteAsync(null);

        await vm.RunActionCommand.ExecuteAsync(vm.Groups[0].Rows.Single(r => r.Id == AppPermissionId.SendSms));

        Assert.Empty(platform.Requested);
    }

    [Fact]
    public async Task SettingsGroup_ShowsTheLivePermissionsSummary()
    {
        var platform = new FakePermissionPlatform();
        platform.States[AppPermissionId.SendSms] = AppPermissionGrantState.Denied;
        var group = new SettingsGroupViewModel(
            new FakeAdminSession(), new FakeFeatureFlagService(), new FakeNavigation(),
            NullLogger<SettingsGroupViewModel>.Instance, CreateService(platform));
        group.ApplyQuery(new Dictionary<string, object> { [SettingsGroups.QueryKey] = SettingsGroups.Security });

        await group.LoadCommand.ExecuteAsync(null);

        var row = group.Entries.Single(e => e.Title == AppResources.SettingsTilePermissions);
        Assert.Equal("17 von 18 erteilt · 1 fehlen", row.Subtitle);
        Assert.True(AdminRoutes.Contains(Routes.PermissionsSettings));
    }

    [Fact]
    public void PermissionsPage_AvoidsFlexLayoutAndBindingContextWithIsVisibleOnGridChildren()
    {
        var doc = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/PermissionsSettingsPage.xaml"));
        var descendants = doc.Descendants().ToList();

        Assert.DoesNotContain(descendants, e => e.Name.LocalName == "FlexLayout");
        foreach (var child in descendants.Where(e => e.Name.LocalName == "Grid").SelectMany(g => g.Elements()))
        {
            Assert.False(child.Attribute("BindingContext") is not null && child.Attribute("IsVisible") is not null);
        }

        var shell = File.ReadAllText(Path.Combine(Path.GetDirectoryName(ManifestPath())!, "..", "..", "AppShell.xaml.cs"));
        Assert.Contains("Routes.PermissionsSettings", shell, StringComparison.Ordinal);
    }

    private static List<string> DeclaredPermissions(XDocument manifest) => manifest.Descendants()
        .Where(e => e.Name.LocalName is "uses-permission" or "uses-permission-sdk-23")
        .Select(e => (string?)e.Attribute(AndroidNs + "name"))
        .Where(n => n is not null)
        .Select(n => n!)
        .ToList();

    private static string ManifestPath()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(directory!.FullName, "Platforms", "Android", "AndroidManifest.xml");
    }

    private static PermissionsOverviewService CreateService(
        IPermissionPlatform platform,
        FakeFeatureFlagService? features = null,
        FakeAppSettingsLauncher? launcher = null) =>
        new(platform, features ?? new FakeFeatureFlagService(), new FakeSettingsService(), new FakePlaceTrackingService(),
            launcher ?? new FakeAppSettingsLauncher(), NullLogger<PermissionsOverviewService>.Instance);

    private static PermissionsSettingsViewModel CreateViewModel(
        IPermissionPlatform platform,
        FakeFeatureFlagService? features = null,
        FakeAppSettingsLauncher? launcher = null) =>
        new(new FakeAdminSession(), CreateService(platform, features, launcher), NullLogger<PermissionsSettingsViewModel>.Instance);

    private sealed class FakePermissionPlatform : IPermissionPlatform
    {
        public Dictionary<AppPermissionId, AppPermissionGrantState> States { get; } = new();

        public List<AppPermissionId> Requested { get; } = new();

        public bool GrantOnRequest { get; set; }

        public bool IsSupported => true;

        public AppPermissionGrantState GetState(AppPermissionId id) =>
            States.TryGetValue(id, out var state) ? state : AppPermissionGrantState.Granted;

        public bool CanRequestDirectly(AppPermissionId id) => PermissionCatalog.Get(id).Category == AppPermissionCategory.Runtime;

        public Task RequestAsync(AppPermissionId id)
        {
            Requested.Add(id);
            if (GrantOnRequest)
            {
                States[id] = AppPermissionGrantState.Granted;
            }

            return Task.CompletedTask;
        }
    }
}
