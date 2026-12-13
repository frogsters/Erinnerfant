using System.Xml.Linq;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Places overview with map and list (issue #77).</summary>
public class Issue77PlacesOverviewTests
{
    private static readonly DateTime Visit = new(2026, 7, 1, 10, 0, 0, DateTimeKind.Utc);

    private static readonly TimeZoneInfo Vienna = TimeZoneInfo.FindSystemTimeZoneById("Europe/Vienna");

    // ---- Service ----

    [Fact]
    public async Task Service_ListsActivePlacesSuggestionsVehiclesAndUnnamedClusters()
    {
        var repo = new FakePlaces();
        var home = repo.AddPlace("Zuhause", PlaceStatus.Active, 48.2, 16.37);
        var bakery = repo.AddPlace("Bäckerei", PlaceStatus.Suggested, 48.21, 16.38);
        repo.AddPlace("Verworfen", PlaceStatus.Dismissed, 48.22, 16.39);
        var car = repo.AddVehicle("Auto");
        var cluster = repo.AddCluster(48.23, 16.4, placeId: null);
        repo.AddCluster(48.24, 16.41, placeId: home.Id);
        repo.AddCluster(48.25, 16.42, placeId: null, suppressed: true);

        var overview = await CreateService(repo).GetOverviewAsync();

        Assert.Equal(PlaceOverviewKind.Place, overview.Items.Single(i => i.Id == home.Id).Kind);
        Assert.Equal(PlaceOverviewKind.Suggestion, overview.Items.Single(i => i.Id == bakery.Id).Kind);
        Assert.Equal(PlaceOverviewKind.Vehicle, overview.Items.Single(i => i.Id == car.Id).Kind);
        var unnamed = Assert.Single(overview.Items, i => i.Kind == PlaceOverviewKind.UnnamedCluster);
        Assert.Equal(cluster.Id, unnamed.Id);
        Assert.Equal(Place.DefaultRadiusMeters, unnamed.RadiusMeters);
        Assert.Equal(4, overview.Items.Count);
    }

    [Fact]
    public async Task Service_KeepsVehiclesAndInvalidCoordinatesOffTheMap()
    {
        var repo = new FakePlaces();
        var car = repo.AddVehicle("Auto");
        car.Latitude = 48.2;
        car.Longitude = 16.3;
        var broken = repo.AddPlace("Kaputt", PlaceStatus.Active, 120, 16.3);
        var noCoordinates = repo.AddPlace("Ohne", PlaceStatus.Active, null, null);
        repo.AddPlace("Gut", PlaceStatus.Active, 48.2, 16.3);

        var overview = await CreateService(repo).GetOverviewAsync();
        var map = overview.MapItems(new PlaceOverviewFilter());

        Assert.Equal(["Gut"], map.Select(i => i.Name));
        Assert.False(overview.Items.Single(i => i.Id == car.Id).HasPosition);
        Assert.False(overview.Items.Single(i => i.Id == broken.Id).HasPosition);
        Assert.Contains(overview.ListItems(), i => i.Id == noCoordinates.Id);
        Assert.Contains(overview.ListItems(), i => i.Id == car.Id);
    }

    [Fact]
    public async Task Service_ConvertsTheLastVisitToLocalTime()
    {
        var repo = new FakePlaces();
        var place = repo.AddPlace("Zuhause", PlaceStatus.Active, 48.2, 16.37);
        place.LastVisitUtc = Visit;
        place.VisitCount = 7;

        var item = (await CreateService(repo).GetOverviewAsync()).Items.Single();

        Assert.Equal(new DateTime(2026, 7, 1, 12, 0, 0), item.LastVisitLocal);
        Assert.Equal(7, item.VisitCount);
    }

    [Fact]
    public async Task ListItems_ArePlacesAndVehiclesSortedByName()
    {
        var repo = new FakePlaces();
        repo.AddPlace("Zuhause", PlaceStatus.Active, 48.2, 16.37);
        repo.AddPlace("Arzt", PlaceStatus.Active, 48.21, 16.37);
        repo.AddPlace("Vorschlag", PlaceStatus.Suggested, 48.22, 16.37);
        repo.AddVehicle("Mein Auto");
        repo.AddCluster(48.23, 16.4, placeId: null);

        var list = (await CreateService(repo).GetOverviewAsync()).ListItems();

        Assert.Equal(["Arzt", "Mein Auto", "Zuhause"], list.Select(i => i.Name));
    }

    // ---- GeoBounds ----

    [Theory]
    [InlineData(48.2, 16.3, true)]
    [InlineData(-90, -180, true)]
    [InlineData(90, 180, true)]
    [InlineData(90.1, 0, false)]
    [InlineData(0, -180.1, false)]
    [InlineData(double.NaN, 0, false)]
    public void GeoBounds_ValidatesCoordinates(double latitude, double longitude, bool valid)
    {
        Assert.Equal(valid, GeoBounds.IsValid(latitude, longitude));
        Assert.Equal(valid, GeoBounds.TryCreate(latitude, longitude) is not null);
    }

    [Fact]
    public void GeoBounds_EnclosesAllPointsWithAMargin()
    {
        var points = new[] { new GeoCoordinate(48.0, 16.0), new GeoCoordinate(48.1, 16.2) };

        var bounds = GeoBounds.Around(points)!;

        Assert.True(bounds.South < 48.0 && bounds.North > 48.1);
        Assert.True(bounds.West < 16.0 && bounds.East > 16.2);
        Assert.All(points, p => Assert.True(bounds.Contains(p)));
        Assert.Equal(48.05, bounds.Center.Latitude, 3);
    }

    [Fact]
    public void GeoBounds_OfASinglePointStillHasAnArea_AndNoPointsHaveNone()
    {
        var bounds = GeoBounds.Around([new GeoCoordinate(48.2, 16.37)])!;

        Assert.True(bounds.North > bounds.South);
        Assert.True(bounds.East > bounds.West);
        Assert.Null(GeoBounds.Around([]));
    }

    // ---- Colors ----

    [Theory]
    [InlineData("#0B6E4F")]
    [InlineData("#1565C0")]
    [InlineData("#C62828")]
    [InlineData("#FFD54F")]
    public void SuggestionColor_IsTheComplementaryHueAndReadableOnTheMap(string accentHex)
    {
        var accent = RgbColor.Parse(accentHex);

        var suggestion = PlaceMapColors.ForSuggestion(accent);

        var difference = Math.Abs(PlaceMapColors.HueOf(suggestion) - PlaceMapColors.HueOf(accent));
        Assert.InRange(Math.Min(difference, 360 - difference), 175, 180);
        Assert.True(ColorContrastHelper.ContrastRatio(suggestion, RgbColor.Parse("#F2EFE9")) >= PlaceMapColors.MinimumContrast);
        Assert.Equal(accent, PlaceMapColors.ForPlace(accent));
    }

    [Fact]
    public void SuggestionColor_OfAGreyAccentStillDiffersFromIt()
    {
        var grey = RgbColor.Parse("#808080");

        Assert.NotEqual(grey, PlaceMapColors.ForSuggestion(grey));
    }

    [Fact]
    public void MapColors_AreNotHardCoded()
    {
        var factory = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Markup", "CodeBehind", "Controls", "PlacesMapFactory.cs"));

        Assert.Contains("ThemeColorKeys.Primary", factory, StringComparison.Ordinal);
        Assert.Contains("PlaceMapColors.ForSuggestion", factory, StringComparison.Ordinal);
        Assert.DoesNotMatch("Color\\.FromArgb\\(\\s*\\d|#[0-9A-Fa-f]{6}", factory);
    }

    // ---- Visibility ----

    [Fact]
    public void UnnamedClusters_AreOnTheMapByDefault_AndTheFilterHidesThem()
    {
        var cluster = Item(PlaceOverviewKind.UnnamedCluster);

        Assert.True(new PlaceOverviewFilter().ShowUnnamedClusters);
        Assert.True(PlaceOverviewVisibility.IsOnMap(cluster, new PlaceOverviewFilter()));
        Assert.False(PlaceOverviewVisibility.IsOnMap(cluster, new PlaceOverviewFilter(ShowUnnamedClusters: false)));
        Assert.False(PlaceOverviewVisibility.IsInList(cluster));
    }

    [Fact]
    public void Suggestions_AreOnTheMapInNormalMode_AndHiddenInSimpleView()
    {
        var suggestion = Item(PlaceOverviewKind.Suggestion);

        Assert.True(PlaceOverviewVisibility.IsOnMap(suggestion, new PlaceOverviewFilter(IsSimpleView: false)));
        Assert.False(PlaceOverviewVisibility.IsOnMap(suggestion, new PlaceOverviewFilter(IsSimpleView: true)));
    }

    [Fact]
    public void ConfirmedPlaces_AreAlwaysShown_VehiclesNeverOnTheMap()
    {
        Assert.True(PlaceOverviewVisibility.IsOnMap(Item(PlaceOverviewKind.Place), new PlaceOverviewFilter(false, true)));
        Assert.False(PlaceOverviewVisibility.IsOnMap(Item(PlaceOverviewKind.Vehicle), new PlaceOverviewFilter()));
        Assert.False(PlaceOverviewVisibility.IsOnMap(Item(PlaceOverviewKind.Place) with { Position = null }, new PlaceOverviewFilter()));
        Assert.True(PlaceOverviewVisibility.IsInList(Item(PlaceOverviewKind.Vehicle)));
    }

    // ---- Admin switch ----

    [Theory]
    [InlineData(PlaceAddPermission.Automatic, false, true)]
    [InlineData(PlaceAddPermission.Automatic, true, false)]
    [InlineData(PlaceAddPermission.Allowed, true, true)]
    [InlineData(PlaceAddPermission.Allowed, false, true)]
    [InlineData(PlaceAddPermission.Blocked, false, false)]
    [InlineData(PlaceAddPermission.Blocked, true, false)]
    public void AddPermission_DefaultsToBlockedOnlyInSimpleView(PlaceAddPermission permission, bool simpleView, bool expected)
    {
        Assert.Equal(expected, PlaceAddPolicy.CanUserAdd(permission, simpleView));
    }

    [Theory]
    [InlineData(PlaceAddPermission.Automatic)]
    [InlineData(PlaceAddPermission.Allowed)]
    [InlineData(PlaceAddPermission.Blocked)]
    public void AddPermission_IsPersisted(PlaceAddPermission permission)
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(PlaceAddPermission: permission));

        var loaded = AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

        Assert.Equal(permission, loaded.PlaceAddPermission);
        Assert.Equal(PlaceAddPermission.Automatic, new AppSettings().PlaceAddPermission);
    }

    // ---- View model ----

    [Fact]
    public async Task ViewModel_StartsOnTheMap_AndSwitchesToTheList()
    {
        var (vm, _, _) = await CreateViewModelAsync();

        Assert.True(vm.IsMapMode);
        vm.ShowListCommand.Execute(null);
        Assert.True(vm.IsListMode);
        vm.ShowMapCommand.Execute(null);
        Assert.True(vm.IsMapMode);
    }

    [Fact]
    public async Task ViewModel_FilterHidesUnnamedPlacesOnTheMap()
    {
        var (vm, _, _) = await CreateViewModelAsync();
        Assert.Contains(vm.MapRows, r => r.Item.Kind == PlaceOverviewKind.UnnamedCluster);

        vm.ToggleUnnamedCommand.Execute(null);

        Assert.DoesNotContain(vm.MapRows, r => r.Item.Kind == PlaceOverviewKind.UnnamedCluster);
        Assert.Equal(Erinnerfant.Resources.Strings.AppResources.PlacesOverviewShowUnnamed, vm.UnnamedFilterText);
    }

    [Fact]
    public async Task ViewModel_HidesSuggestionsInSimpleView()
    {
        var (normal, _, _) = await CreateViewModelAsync(new AppSettings());
        var (simple, _, _) = await CreateViewModelAsync(new AppSettings(SimpleView: true));

        Assert.Contains(normal.MapRows, PlacesOverviewViewModel.UsesContrastColor);
        Assert.DoesNotContain(simple.MapRows, PlacesOverviewViewModel.UsesContrastColor);
        Assert.False(simple.CanAddPlace);
        Assert.True(normal.CanAddPlace);
    }

    [Fact]
    public async Task ViewModel_AddsAPlaceOnlyWhenAllowed()
    {
        var (blocked, blockedNavigation, _) = await CreateViewModelAsync(new AppSettings(PlaceAddPermission: PlaceAddPermission.Blocked));
        await blocked.AddPlaceCommand.ExecuteAsync(null);
        Assert.Empty(blockedNavigation.Pushed);

        var (allowed, navigation, _) = await CreateViewModelAsync(new AppSettings(SimpleView: true, PlaceAddPermission: PlaceAddPermission.Allowed));
        await allowed.AddPlaceCommand.ExecuteAsync(null);
        var pushed = Assert.Single(navigation.Pushed);
        Assert.Equal(Routes.PlaceAdd, pushed.Route);
        Assert.True((bool)pushed.Parameters![PlaceAddPolicy.UserAddParameter]);
    }

    [Fact]
    public async Task ViewModel_PinOpensTheActionSheet_AndRowsNavigate()
    {
        var (vm, _, maps) = await CreateViewModelAsync();
        var home = vm.MapRows.First(r => r.Item.Kind == PlaceOverviewKind.Place);

        vm.OpenPin(home.Item.Id);

        Assert.True(vm.Menus.IsOpen);
        var row = vm.Rows.Single(r => r.Name == "Zuhause");
        await row.NavigateCommand.ExecuteAsync(null);
        Assert.Contains(maps.Opened, o => o.Contains("Zuhause", StringComparison.Ordinal));
        Assert.DoesNotContain(vm.Rows, r => r.Item.Kind == PlaceOverviewKind.UnnamedCluster);
    }

    [Fact]
    public async Task ViewModel_ShowOnBigMap_FocusesThePlace()
    {
        var (vm, _, _) = await CreateViewModelAsync();
        vm.ShowListCommand.Execute(null);
        var row = vm.Rows.Single(r => r.Name == "Zuhause");

        row.ShowOnMapCommand.Execute(null);

        Assert.True(vm.IsMapMode);
        Assert.Equal(row.Item.Id, vm.Focused?.Item.Id);
    }

    // ---- Navigation ----

    [Fact]
    public void PlacesOverview_IsATopLevelFlyoutEntry_AndTheFiveTabsStay()
    {
        var shell = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml")).Descendants().ToList();

        Assert.Contains(shell, e => e.Name.LocalName == "ShellContent" && ((string?)e.Attribute("Route"))?.Contains("PlacesOverview", StringComparison.Ordinal) == true);
        var tabs = shell.Single(e => e.Name.LocalName == "FlyoutItem" && (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "MainTabs");
        Assert.Equal(5, tabs.Elements().Count(e => e.Name.LocalName == "ShellContent"));
        Assert.DoesNotContain(tabs.Elements(), e => ((string?)e.Attribute("Route"))?.Contains("PlacesOverview", StringComparison.Ordinal) == true);
        Assert.Equal(FeatureNames.Places, FeatureRoutes.GetRequiredFeature(Routes.PlacesOverview));
        Assert.Equal(FeatureNames.Places, FeatureRoutes.GetRequiredFeature(Routes.PlaceAdd));
        Assert.Contains("Routes.PlaceAdd", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void Startup_RegistersSkiaSharpAndThePlacesOverview()
    {
        var program = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Startup", "MauiProgram.cs"));

        Assert.Contains(".UseSkiaSharp()", program, StringComparison.Ordinal);
        Assert.Contains("AddSingleton<IPlaceOverviewService, PlaceOverviewService>", program, StringComparison.Ordinal);
        Assert.Contains("AddTransient<PlacesOverviewPage>", program, StringComparison.Ordinal);
    }

    // ---- Markup ----

    [Fact]
    public void Page_HasLargeMapListToggle_FilterAndAddButtons()
    {
        var page = Load("Views", "PlacesOverviewPage.xaml");

        foreach (var name in new[] { "MapModeButton", "ListModeButton", "AddPlaceButton" })
        {
            Assert.True(MinimumHeight(page, name) >= 56, name);
        }

        Assert.True(MinimumHeight(page, "UnnamedFilterButton") >= 48);
        Assert.Contains(page, e => (string?)e.Attribute("Text") == "{x:Static strings:AppResources.PlacesOverviewAttribution}");
        Assert.Contains(page, e => e.Name.LocalName == "MapControl");
    }

    [Theory]
    [InlineData("PlacesOverviewPage.xaml")]
    [InlineData("DiaryPage.xaml")]
    public void Lists_ReuseTheExpandableRow(string page)
    {
        var markup = Load("Views", page);

        Assert.Contains(markup, e => e.Name.LocalName == "ExpandableRowView");
    }

    [Fact]
    public void PlaceRow_ShowsOnlyTheNameCollapsed_AndAMapWithActionsExpanded()
    {
        var row = Load("Views", "PlacesOverviewPage.xaml").Single(e => e.Name.LocalName == "ExpandableRowView");
        var details = row.Elements().Single(e => e.Name.LocalName == "ExpandableRowView.Details").Descendants().ToList();

        Assert.Equal("{Binding Name}", (string?)row.Attribute("Title"));
        Assert.Null(row.Attribute("Caption"));
        Assert.Contains(details, e => e.Name.LocalName == "PlaceMiniMapView" && (string?)e.Attribute("IsActive") == "{Binding IsExpanded}");
        Assert.Contains(details, e => (string?)e.Attribute("Command") == "{Binding NavigateCommand}");
        Assert.Contains(details, e => (string?)e.Attribute("Command") == "{Binding ShowOnMapCommand}");
    }

    [Fact]
    public void ExpandableRow_DeclaresItsContentExplicitly()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "ExpandableRowView.xaml")).Root!;
        var codeBehind = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Controls", "ExpandableRowView.xaml.cs"));

        Assert.Equal("ContentView.Content", root.Elements().Single().Name.LocalName);
        Assert.DoesNotContain("[ContentProperty", codeBehind, StringComparison.Ordinal);
    }

    [Fact]
    public void AdminPlacesPage_OffersTheAddSwitch()
    {
        var page = Load("Views", "PlacesPage.xaml");

        Assert.Contains(page, e => ((string?)e.Attribute("BindableLayout.ItemsSource") ?? (string?)e.Attribute("BindingContext") ?? string.Empty).Contains("AddPermissionGroup", StringComparison.Ordinal));
    }

    private static List<XElement> Load(params string[] path) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(path)).Descendants().ToList();

    private static double MinimumHeight(List<XElement> page, string name)
    {
        var element = page.Single(e => (string?)e.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == name);
        return double.Parse((string?)element.Attribute("MinimumHeightRequest") ?? "0", System.Globalization.CultureInfo.InvariantCulture);
    }

    private static PlaceOverviewItem Item(PlaceOverviewKind kind) =>
        new(Guid.NewGuid(), kind, "Ort", null, new GeoCoordinate(48.2, 16.37), 100, 1, null);

    private static PlaceOverviewService CreateService(FakePlaces repo) =>
        new(repo, NullLogger<PlaceOverviewService>.Instance, Vienna);

    private static async Task<(PlacesOverviewViewModel ViewModel, FakeNavigation Navigation, DashboardViewModelTests.StubMapLauncher Maps)> CreateViewModelAsync(AppSettings? settings = null)
    {
        var repo = new FakePlaces();
        repo.AddPlace("Zuhause", PlaceStatus.Active, 48.2, 16.37);
        repo.AddPlace("Vorschlag", PlaceStatus.Suggested, 48.21, 16.38);
        repo.AddVehicle("Auto");
        repo.AddCluster(48.23, 16.4, placeId: null);
        var settingsService = new FakeSettingsService();
        settingsService.Save(settings ?? new AppSettings());
        var navigation = new FakeNavigation();
        var maps = new DashboardViewModelTests.StubMapLauncher();
        var vm = new PlacesOverviewViewModel(CreateService(repo), settingsService, maps, navigation, NullLogger<PlacesOverviewViewModel>.Instance);
        await vm.LoadCommand.ExecuteAsync(null);
        return (vm, navigation, maps);
    }

    private sealed class FakePlaces : IPlaceRepository
    {
        private readonly List<Place> _places = new();
        private readonly List<LocationCluster> _clusters = new();

        public Place AddPlace(string name, PlaceStatus status, double? latitude, double? longitude)
        {
            var place = new Place { Id = Guid.NewGuid(), Name = name, Status = status, Latitude = latitude, Longitude = longitude, Source = PlaceSource.Manual };
            _places.Add(place);
            return place;
        }

        public Place AddVehicle(string name)
        {
            var vehicle = new Place { Id = Guid.NewGuid(), Name = name, Status = PlaceStatus.Active, Icon = PlaceIcon.Car, Source = PlaceSource.Vehicle };
            _vehicles.Add(vehicle);
            return vehicle;
        }

        public LocationCluster AddCluster(double latitude, double longitude, Guid? placeId, bool suppressed = false)
        {
            var cluster = new LocationCluster { Id = Guid.NewGuid(), Latitude = latitude, Longitude = longitude, PlaceId = placeId, IsSuppressed = suppressed, VisitCount = 3, LastVisitUtc = Visit };
            _clusters.Add(cluster);
            return cluster;
        }

        private readonly List<Place> _vehicles = new();

        public Task<IReadOnlyList<Place>> GetPlacesAsync(bool includeDismissed = false) =>
            Task.FromResult<IReadOnlyList<Place>>(_places.Where(p => includeDismissed || p.Status != PlaceStatus.Dismissed).ToList());

        public Task<Place?> GetPlaceAsync(Guid id) => Task.FromResult(_places.FirstOrDefault(p => p.Id == id));

        public Task<IReadOnlyList<Place>> GetVehiclesAsync() => Task.FromResult<IReadOnlyList<Place>>(_vehicles);

        public Task SavePlaceAsync(Place place) => throw new NotSupportedException();

        public Task DeletePlaceAsync(Guid id) => throw new NotSupportedException();

        public Task<IReadOnlyList<LocationCluster>> GetClustersAsync() => Task.FromResult<IReadOnlyList<LocationCluster>>(_clusters);

        public Task<LocationCluster?> GetClusterOfPlaceAsync(Guid placeId) => throw new NotSupportedException();

        public Task SaveClusterAsync(LocationCluster cluster) => throw new NotSupportedException();

        public Task SaveVisitAsync(PlaceVisit visit, LocationCluster? cluster, Place? place) => throw new NotSupportedException();

        public Task<IReadOnlyList<PlaceVisit>> GetVisitsAsync(DateTime fromUtc, DateTime toUtc) => throw new NotSupportedException();
    }
}
