using System.Text.RegularExpressions;
using System.Xml.Linq;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public partial class SettingsViewModelTests
{
    /// <summary>Admin pages that are opened from within a settings area instead of from a tile.</summary>
    private static readonly string[] DetailPages =
        [Routes.Settings, Routes.PersonEdit, Routes.PlaceEdit, Routes.VehicleEdit, Routes.ContactEdit, Routes.ScoringRecords];

    private readonly FakeAdminSession _session = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeNavigation _navigation = new();
    private readonly SettingsViewModel _viewModel;

    public SettingsViewModelTests()
    {
        _viewModel = new SettingsViewModel(_session, _features, _navigation, NullLogger<SettingsViewModel>.Instance);
    }

    [Fact]
    public void Load_ShowsATileForEverySettingsArea()
    {
        _viewModel.LoadCommand.Execute(null);

        Assert.Equal(
            [
                Routes.AppearanceSettings, Routes.DashboardWidgetSettings, Routes.SecuritySettings, Routes.EmergencySettings, Routes.Contacts,
                Routes.Places, Routes.ProactiveSettings, Routes.FeatureSettings, Routes.PhotoSettings, Routes.KioskSettings, Routes.QuickLaunchSettings,
                Routes.DemoSettings, Routes.AdminDashboard, Routes.Setup
            ],
            _viewModel.Tiles.Select(t => t.Route));
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public void Tiles_CoverEveryAdminAreaSoNoSettingIsLost()
    {
        _viewModel.LoadCommand.Execute(null);

        var areas = AdminRoutes.All.Except(DetailPages).Order(StringComparer.Ordinal);

        Assert.Equal(areas, _viewModel.Tiles.Select(t => t.Route).Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Tiles_HaveAKeywordADescriptionAnIconAndAnAccessibleName()
    {
        _viewModel.LoadCommand.Execute(null);

        Assert.All(_viewModel.Tiles, tile =>
        {
            Assert.False(string.IsNullOrWhiteSpace(tile.Title));
            Assert.False(string.IsNullOrWhiteSpace(tile.Description));
            Assert.False(string.IsNullOrWhiteSpace(tile.Glyph));
            Assert.Contains(tile.Title, tile.AccessibleName, StringComparison.Ordinal);
            Assert.Contains(tile.Description, tile.AccessibleName, StringComparison.Ordinal);
        });
        Assert.Equal(_viewModel.Tiles.Count, _viewModel.Tiles.Select(t => t.Title).Distinct().Count());
    }

    [Fact]
    public void Tiles_UseConciseGermanKeywords()
    {
        _viewModel.LoadCommand.Execute(null);

        Assert.Equal("Darstellung", _viewModel.Tiles[0].Title);
        Assert.Contains("Notfall", _viewModel.Tiles.Select(t => t.Title));
        Assert.All(_viewModel.Tiles, tile => Assert.True(tile.Title.Length <= 16, $"'{tile.Title}' is too long for a tile."));
    }

    [Fact]
    public void Load_ArrangesTheTilesInRowsOfTwoInTheSameOrder()
    {

        _viewModel.LoadCommand.Execute(null);

        Assert.Equal(_viewModel.Tiles.Count / 2, _viewModel.TileRows.Count);
        Assert.Equal(_viewModel.Tiles, _viewModel.TileRows.SelectMany(r => new[] { r.Left, r.Right! }));
        Assert.All(_viewModel.TileRows, row => Assert.True(row.HasRight));
    }

    [Fact]
    public void Load_LeavesTheRightColumnOfTheLastRowEmptyForAnOddNumberOfTiles()
    {
        _features.Disabled.Add(FeatureNames.Places);
        _viewModel.LoadCommand.Execute(null);

        var last = _viewModel.TileRows[^1];
        Assert.Equal(_viewModel.Tiles[^1], last.Left);
        Assert.Null(last.Right);
        Assert.False(last.HasRight);
        Assert.Equal(_viewModel.Tiles.Count, _viewModel.TileRows.Sum(r => r.HasRight ? 2 : 1));
    }

    [Fact]
    public void Load_RebuildsTheRowsWithoutDuplicates()
    {
        _viewModel.LoadCommand.Execute(null);
        var rows = _viewModel.TileRows.Count;

        _viewModel.LoadCommand.Execute(null);

        Assert.Equal(rows, _viewModel.TileRows.Count);
    }

    [Fact]
    public async Task OpeningATileOfARow_PushesItsArea()
    {
        _viewModel.LoadCommand.Execute(null);

        await _viewModel.TileRows[1].Right!.OpenCommand.ExecuteAsync(null);

        Assert.Equal(_viewModel.Tiles[3].Route, Assert.Single(_navigation.Pushed).Route);
    }

    [Theory]
    [InlineData(FeatureNames.EmergencyHelp, Routes.EmergencySettings)]
    [InlineData(FeatureNames.Places, Routes.Places)]
    [InlineData(FeatureNames.Contacts, Routes.Contacts)]
    public void Load_HidesTheAreasOfDisabledFeatures(string feature, string route)
    {
        _features.Disabled.Add(feature);

        _viewModel.LoadCommand.Execute(null);

        Assert.DoesNotContain(route, _viewModel.Tiles.Select(t => t.Route));
        Assert.Contains(Routes.AppearanceSettings, _viewModel.Tiles.Select(t => t.Route));
    }

    [Fact]
    public void Load_ShowsAnAreaAgainOnceItsFeatureIsEnabled()
    {
        _features.Disabled.Add(FeatureNames.Places);
        _viewModel.LoadCommand.Execute(null);

        _features.Disabled.Clear();
        _viewModel.LoadCommand.Execute(null);

        Assert.Contains(Routes.Places, _viewModel.Tiles.Select(t => t.Route));
        Assert.Equal(_viewModel.Tiles.Count, _viewModel.Tiles.Distinct().Count());
    }

    [Fact]
    public async Task OpeningATile_PushesItsAreaBelowTheSettingsStartPage()
    {
        _viewModel.LoadCommand.Execute(null);
        var tile = _viewModel.Tiles.Single(t => t.Route == Routes.Places);

        await tile.OpenCommand.ExecuteAsync(null);

        Assert.Equal(Routes.Places, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public async Task OpeningATile_IsRefusedWhileTheAdminTierIsLocked()
    {
        _viewModel.LoadCommand.Execute(null);
        _session.IsAdminUnlocked = false;

        await _viewModel.Tiles[0].OpenCommand.ExecuteAsync(null);

        Assert.Empty(_navigation.Pushed);
    }

    [Fact]
    public void SettingsStartPage_IsTheOnlySettingsEntryOfTheShell()
    {
        var shell = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml")).Root!;
        var topLevelRoutes = shell.Descendants().Where(e => e.Name.LocalName == "ShellContent")
            .Select(e => ((string)e.Attribute("Route")!).Replace("{x:Static services:Routes.", string.Empty, StringComparison.Ordinal).TrimEnd('}'))
            .ToArray();

        Assert.Contains(nameof(Routes.Settings), topLevelRoutes);
        Assert.Single(topLevelRoutes, route => AdminRoutes.Contains(RouteValue(route)));
    }

    [Fact]
    public void EveryTileRoute_IsRegisteredAsASubPage()
    {
        _viewModel.LoadCommand.Execute(null);
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));
        var registered = RegisteredRoute().Matches(code).Select(m => RouteValue(m.Groups[1].Value)).ToHashSet();

        Assert.All(_viewModel.Tiles, tile => Assert.Contains(tile.Route, registered));
    }

    [Fact]
    public void SetupLocation_OpensTheSetupBelowTheSettingsStartPage()
    {
        Assert.Equal($"{Routes.Settings}/{Routes.Setup}", Routes.SettingsSetup);
        Assert.True(AdminRoutes.RequiresAdmin($"//{Routes.SettingsSetup}"));
    }

    [Fact]
    public void Texts_AreGerman()
    {
        Assert.Equal("Einstellungen", AppResources.SettingsHeadline);
        Assert.Equal("Darstellung", AppResources.AppearanceSettingsTitle);
    }

    private static string RouteValue(string constantName) =>
        (string)typeof(Routes).GetField(constantName)!.GetValue(null)!;

    [GeneratedRegex(@"Routing\.RegisterRoute\(Routes\.(\w+),")]
    private static partial Regex RegisteredRoute();
}
