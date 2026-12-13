using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The dynamic column width of the start page widgets "Offene Listen" and "Meine Orte" (issue #66): one widget fills the
/// full width, two share it half and half, more flow into rows of the text-size columns, and a single widget left over in
/// the last row uses the full width instead of leaving an empty half.
/// </summary>
public sealed class DashboardWidgetColumnsTests : IAsyncLifetime
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 13, 9, 0, 0, TimeSpan.Zero));
    private readonly FakeFeatureFlagService _features = new();
    private readonly TestDatabase _db = new();
    private readonly FeatureFlagService _realFeatures;
    private readonly ListService _listService;

    public DashboardWidgetColumnsTests()
    {
        _realFeatures = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _listService = new ListService(_db.Lists, _db.Database, _db.People, _realFeatures, _time, NullLogger<ListService>.Instance);
    }

    public static TheoryData<int, int[]> NormalTextRows => new()
    {
        { 0, [] },
        { 1, [1] },
        { 2, [2] },
        { 3, [2, 1] },
        { 4, [2, 2] },
        { 5, [2, 2, 1] },
        { 7, [2, 2, 2, 1] }
    };

    public static TheoryData<TextScale, int, int[]> ScaledRows => new()
    {
        { TextScale.ExtraSmall, 1, [1] },
        { TextScale.ExtraSmall, 2, [2] },
        { TextScale.ExtraSmall, 3, [2, 1] },
        { TextScale.Small, 4, [2, 2] },
        { TextScale.Large, 2, [2] },
        { TextScale.Large, 3, [2, 1] },
        { TextScale.ExtraLarge, 0, [] },
        { TextScale.ExtraLarge, 1, [1] },
        { TextScale.ExtraLarge, 2, [1, 1] },
        { TextScale.ExtraLarge, 3, [1, 1, 1] },
        { TextScale.ExtraLarge, 4, [1, 1, 1, 1] }
    };

    public Task InitializeAsync() => _realFeatures.InitializeAsync();

    public async Task DisposeAsync()
    {
        _realFeatures.Dispose();
        await _db.DisposeAsync();
    }

    [Theory]
    [MemberData(nameof(NormalTextRows))]
    public async Task Places_ShareTheFullWidthInRowsOfTheNormalColumnCount(int count, int[] rowColumns)
    {
        var (section, _) = CreatePlaces(count, new FakeSettingsService());

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(count, section.Places.Count);
        Assert.Equal(rowColumns, section.Rows.Select(r => r.Columns));
        Assert.Equal(rowColumns, section.Rows.Select(r => r.Places.Count));
        Assert.Equal(section.Places, section.Rows.SelectMany(r => r.Places));
    }

    [Theory]
    [MemberData(nameof(NormalTextRows))]
    public async Task Lists_ShareTheFullWidthInRowsOfTheNormalColumnCount(int count, int[] rowColumns)
    {
        var section = await CreateListsAsync(count, new FakeSettingsService());

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(count, section.Lists.Count);
        Assert.Equal(rowColumns, section.Rows.Select(r => r.Columns));
        Assert.Equal(rowColumns, section.Rows.Select(r => r.Lists.Count));
        Assert.Equal(section.Lists, section.Rows.SelectMany(r => r.Lists));
    }

    [Theory]
    [MemberData(nameof(ScaledRows))]
    public async Task Places_FollowTheTextSize(TextScale scale, int count, int[] rowColumns)
    {
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings { TextScale = scale });
        var (section, _) = CreatePlaces(count, settings);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(rowColumns, section.Rows.Select(r => r.Columns));
        Assert.Equal(count, section.Rows.Sum(r => r.Places.Count));
    }

    [Theory]
    [MemberData(nameof(ScaledRows))]
    public async Task Lists_FollowTheTextSize(TextScale scale, int count, int[] rowColumns)
    {
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings { TextScale = scale });
        var section = await CreateListsAsync(count, settings);

        await section.LoadCommand.ExecuteAsync(null);

        Assert.Equal(rowColumns, section.Rows.Select(r => r.Columns));
        Assert.Equal(count, section.Rows.Sum(r => r.Lists.Count));
    }

    [Fact]
    public async Task Places_RearrangeLiveWhenTheTextSizeChanges()
    {
        var settings = new FakeSettingsService();
        var (section, _) = CreatePlaces(3, settings);
        await section.LoadCommand.ExecuteAsync(null);
        section.Activate();
        Assert.Equal([2, 1], section.Rows.Select(r => r.Columns));

        settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });
        Assert.Equal(1, section.GridColumnCount);
        Assert.Equal([1, 1, 1], section.Rows.Select(r => r.Columns));

        settings.Save(new AppSettings { TextScale = TextScale.Normal });
        Assert.Equal([2, 1], section.Rows.Select(r => r.Columns));

        section.Deactivate();
        settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });
        Assert.Equal([2, 1], section.Rows.Select(r => r.Columns));

        section.Activate();
        Assert.Equal([1, 1, 1], section.Rows.Select(r => r.Columns));
    }

    [Fact]
    public async Task Lists_RearrangeLiveWhenTheTextSizeChanges()
    {
        var settings = new FakeSettingsService();
        var section = await CreateListsAsync(2, settings);
        await section.LoadCommand.ExecuteAsync(null);
        section.Activate();
        Assert.Equal([2], section.Rows.Select(r => r.Columns));

        settings.Save(new AppSettings { TextScale = TextScale.ExtraLarge });
        Assert.Equal([1, 1], section.Rows.Select(r => r.Columns));

        settings.Save(new AppSettings { TextScale = TextScale.Small });
        Assert.Equal([2], section.Rows.Select(r => r.Columns));
        section.Deactivate();
    }

    [Fact]
    public async Task Places_AdaptTheColumnsWhenPlacesAreAddedAndRemoved()
    {
        var all = Enumerable.Range(1, 4).Select(i => Place("Ort " + i)).ToList();
        var shown = all.Take(1).ToList();
        var section = new DashboardPlacesViewModel(
            new DashboardViewModelTests.StubPlaceService(shown),
            _features,
            new DashboardViewModelTests.StubMapLauncher(),
            new WidgetActionMenuViewModel(),
            new FakeDashboardWidgetSettingsService(),
            new FakeSettingsService(),
            new InlineUiDispatcher(),
            NullLogger<DashboardPlacesViewModel>.Instance);

        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([1], section.Rows.Select(r => r.Columns));
        var single = section.Rows[0];

        shown.Add(all[1]);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([2], section.Rows.Select(r => r.Columns));
        Assert.NotSame(single, section.Rows[0]);

        shown.AddRange(all.Skip(2));
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([2, 2], section.Rows.Select(r => r.Columns));
        var firstRow = section.Rows[0];

        shown.RemoveAt(3);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([2, 1], section.Rows.Select(r => r.Columns));
        Assert.Same(firstRow, section.Rows[0]);

        shown.RemoveRange(1, 2);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([1], section.Rows.Select(r => r.Columns));
    }

    [Fact]
    public async Task Lists_AdaptTheColumnsWhenListsAreAddedAndFinished()
    {
        var first = await _listService.CreateListAsync("Einkauf", ListType.Shopping);
        await _listService.AddItemAsync(first.Id, "Milch");
        var section = CreateLists(new FakeSettingsService());

        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([1], section.Rows.Select(r => r.Columns));

        var second = await _listService.CreateListAsync("Apotheke", ListType.Shopping);
        await _listService.AddItemAsync(second.Id, "Salbe");
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([2], section.Rows.Select(r => r.Columns));

        await _listService.CreateListAsync("Baumarkt", ListType.Shopping);
        await section.LoadCommand.ExecuteAsync(null);
        Assert.Equal([2, 1], section.Rows.Select(r => r.Columns));

        await section.Lists[0].OpenCommand.ExecuteAsync(null);
        foreach (var item in section.OverlayItems.ToList())
        {
            item.IsChecked = true;
        }

        await WaitUntilAsync(() => section.Lists[0].OpenCount == 0);
        await section.CloseOverlayCommand.ExecuteAsync(null);
        Assert.Equal(2, section.Lists.Count);
        Assert.Equal([2], section.Rows.Select(r => r.Columns));
    }

    [Fact]
    public void WidgetProfile_UsesTwoColumnsAndOnlyVeryLargeTextGetsOne()
    {
        Assert.Equal([2, 2, 2, 2, 1], new[] { TextScale.ExtraSmall, TextScale.Small, TextScale.Normal, TextScale.Large, TextScale.ExtraLarge }.Select(ResponsiveGridColumns.Widgets.GetColumns));
    }

    [Theory]
    [InlineData("Places", "PlaceWidgetTile", "Places", "PlaceTileViewModel")]
    [InlineData("Lists", "ListWidgetTile", "Lists", "DashboardListWidgetViewModel")]
    public void MainPage_GridRows_SplitTheFullWidthByTheirOwnColumnCount(string section, string tile, string items, string viewModel)
    {
        var grid = Assert.Single(Load("Views/MainPage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == section + "Grid");

        var row = Assert.Single(grid.Descendants(), e => e.Name.LocalName == "UniformColumnGrid");
        Assert.Equal("{Binding Columns}", (string?)row.Attribute("ColumnCount"));
        Assert.Equal($"{{Binding {items}}}", (string?)row.Attribute("BindableLayout.ItemsSource"));
        var template = Assert.Single(row.Descendants(), e => e.Name.LocalName == "DataTemplate");
        Assert.Equal("vm:" + viewModel, (string?)template.Attribute(X + "DataType"));
        Assert.Equal(tile, Assert.Single(template.Elements()).Name.LocalName);
        Assert.DoesNotContain(grid.DescendantsAndSelf(), e => (string?)e.Attribute("ColumnDefinitions") == "*,*");
    }

    private static XDocument Load(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        Assert.True(condition());
    }

    private static Place Place(string name) =>
        new() { Id = Guid.NewGuid(), Name = name, Icon = PlaceIcon.School, Latitude = 48.2, Longitude = 16.4 };

    private (DashboardPlacesViewModel Section, List<Place> Places) CreatePlaces(int count, FakeSettingsService settings)
    {
        var places = Enumerable.Range(1, count).Select(i => Place("Ort " + i)).ToList();
        var section = new DashboardPlacesViewModel(
            new DashboardViewModelTests.StubPlaceService(places),
            _features,
            new DashboardViewModelTests.StubMapLauncher(),
            new WidgetActionMenuViewModel(),
            new FakeDashboardWidgetSettingsService(new DashboardWidgetSettings { SelectedPlaceIds = places.Select(p => p.Id).ToHashSet() }),
            settings,
            new InlineUiDispatcher(),
            NullLogger<DashboardPlacesViewModel>.Instance);
        return (section, places);
    }

    private DashboardListsViewModel CreateLists(FakeSettingsService settings) =>
        new(_listService, _features, new FakeNavigation(), new FakeDashboardWidgetSettingsService(), new WidgetActionMenuViewModel(), settings, new InlineUiDispatcher(), NullLogger<DashboardListsViewModel>.Instance);

    private async Task<DashboardListsViewModel> CreateListsAsync(int count, FakeSettingsService settings)
    {
        for (var i = 1; i <= count; i++)
        {
            var list = await _listService.CreateListAsync("Liste " + i, ListType.Shopping);
            await _listService.AddItemAsync(list.Id, "Eintrag " + i);
        }

        return CreateLists(settings);
    }
}
