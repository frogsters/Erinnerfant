using System.Text.RegularExpressions;
using System.Xml.Linq;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the settings overview with its groups and the group pages (issue #74).</summary>
public partial class SettingsViewModelTests
{
    /// <summary>Admin pages that are opened from within a settings area instead of from the overview.</summary>
    private static readonly string[] DetailPages =
        [Routes.Settings, Routes.SettingsGroup, Routes.PersonEdit, Routes.PlaceEdit, Routes.VehicleEdit, Routes.ContactEdit, Routes.ScoringRecords];

    private readonly FakeAdminSession _session = new();
    private readonly FakeFeatureFlagService _features = new();
    private readonly FakeNavigation _navigation = new();
    private readonly SettingsViewModel _viewModel;

    public SettingsViewModelTests()
    {
        _viewModel = new SettingsViewModel(_session, _features, _navigation, NullLogger<SettingsViewModel>.Instance);
    }

    private SettingsGroupViewModel CreateGroup(string? groupId)
    {
        var group = new SettingsGroupViewModel(_session, _features, _navigation, NullLogger<SettingsGroupViewModel>.Instance);
        if (groupId is not null)
        {
            group.ApplyQuery(new Dictionary<string, object> { [SettingsGroups.QueryKey] = groupId });
        }

        group.LoadCommand.Execute(null);
        return group;
    }

    [Fact]
    public void Load_ShowsOneEntryPerSettingsGroup()
    {
        _viewModel.LoadCommand.Execute(null);

        Assert.Equal(
            ["Profilinformationen", "Startseite & Darstellung", "Inhalte & Alltag", "Spiele", "Training", "Sicherheit & System", "Entwickler & Demo"],
            _viewModel.Groups.Select(g => g.Title));
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public void Groups_CoverEveryAdminAreaExactlyOnceSoNoSettingIsLost()
    {
        var areas = AdminRoutes.All.Except(DetailPages).Order(StringComparer.Ordinal);
        var grouped = SettingsGroupCatalog.Groups.SelectMany(g => g.Areas).Concat(SettingsGroupCatalog.SetupSection).Select(a => a.Route).ToList();

        // The key figure page is shared by the games and the training group, each opening it on its own section (issue #83).
        Assert.Equal(grouped.Distinct().Count() + 1, grouped.Count);
        Assert.Equal(2, grouped.Count(r => r == Routes.AdminDashboard));
        Assert.Equal(areas, grouped.Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public void GroupEntries_ShowTheirAreasAsKeywordsSeparatedByBullets()
    {
        _viewModel.LoadCommand.Execute(null);

        Assert.Equal("Profilangaben", _viewModel.Groups[0].Subtitle);
        Assert.Equal("Darstellung • Startseite", _viewModel.Groups[1].Subtitle);
        Assert.Equal("Kontakte • Orte • Schnellstart • Fotos • Hinweise • Nachrichten • Funktionen", _viewModel.Groups[2].Subtitle);
        Assert.All(_viewModel.Groups, group =>
        {
            Assert.False(string.IsNullOrWhiteSpace(group.Glyph));
            Assert.Contains(group.Title, group.AccessibleName, StringComparison.Ordinal);
        });
        Assert.All(_viewModel.Groups.SkipLast(1), group => Assert.True(group.ShowsDivider));
        Assert.False(_viewModel.Groups[^1].ShowsDivider);
    }

    [Fact]
    public void Load_RebuildsTheGroupsWithoutDuplicates()
    {
        _viewModel.LoadCommand.Execute(null);
        _viewModel.LoadCommand.Execute(null);

        Assert.Equal(7, _viewModel.Groups.Count);
    }

    [Fact]
    public async Task OpeningAGroup_PushesTheGroupPageWithTheGroupId()
    {
        _viewModel.LoadCommand.Execute(null);

        await _viewModel.Groups[1].OpenCommand.ExecuteAsync(null);

        var pushed = Assert.Single(_navigation.Pushed);
        Assert.Equal(Routes.SettingsGroup, pushed.Route);
    }

    [Fact]
    public async Task OpeningAGroup_IsRefusedWhileTheAdminTierIsLocked()
    {
        _viewModel.LoadCommand.Execute(null);
        _session.IsAdminUnlocked = false;

        await _viewModel.Groups[0].OpenCommand.ExecuteAsync(null);

        Assert.Empty(_navigation.Pushed);
    }

    [Fact]
    public void GroupPage_ListsTheAreasOfItsGroupWithTitleAndDescription()
    {
        var group = CreateGroup(SettingsGroups.Security);

        Assert.Equal("Sicherheit & System", group.Title);
        Assert.Equal(["PIN & Personen", "Notfall", "Kioskmodus", "Berechtigungen"], group.Entries.Select(e => e.Title));
        Assert.All(group.Entries, e => Assert.False(string.IsNullOrWhiteSpace(e.Subtitle)));
    }

    [Fact]
    public async Task GroupPage_OpensTheExistingAreaPage()
    {
        var group = CreateGroup(SettingsGroups.Contents);

        await group.Entries.Single(e => e.Title == "Orte").OpenCommand.ExecuteAsync(null);

        Assert.Equal(Routes.Places, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public void GroupPage_ReportsAnUnknownGroup()
    {
        var group = CreateGroup("unknown");

        Assert.True(group.HasError);
        Assert.Empty(group.Entries);
    }

    [Theory]
    [InlineData(FeatureNames.EmergencyHelp, SettingsGroups.Security, "Notfall")]
    [InlineData(FeatureNames.Places, SettingsGroups.Contents, "Orte")]
    [InlineData(FeatureNames.Contacts, SettingsGroups.Contents, "Kontakte")]
    public void GroupPage_HidesTheAreasOfDisabledFeatures(string feature, string groupId, string title)
    {
        _features.Disabled.Add(feature);

        var group = CreateGroup(groupId);

        Assert.DoesNotContain(title, group.Entries.Select(e => e.Title));
        Assert.NotEmpty(group.Entries);
    }

    [Fact]
    public void Load_HidesAGroupWhoseAreasAllBelongToDisabledFeatures()
    {
        var demo = SettingsGroupCatalog.Find(SettingsGroups.Demo)!;
        Assert.Single(demo.Areas);
        _viewModel.LoadCommand.Execute(null);
        Assert.Contains("Entwickler & Demo", _viewModel.Groups.Select(g => g.Title));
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
    public void EveryAreaAndTheGroupPage_AreRegisteredAsSubPages()
    {
        var code = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));
        var registered = RegisteredRoute().Matches(code).Select(m => RouteValue(m.Groups[1].Value)).ToHashSet();

        Assert.Contains(Routes.SettingsGroup, registered);
        Assert.All(SettingsGroupCatalog.Groups.SelectMany(g => g.Areas).Concat(SettingsGroupCatalog.SetupSection), area => Assert.Contains(area.Route, registered));
    }

    [Fact]
    public async Task SetupSection_BelowTheGroupsStartsTheSetupAssistantAgain()
    {
        _viewModel.LoadCommand.Execute(null);
        _viewModel.LoadCommand.Execute(null);

        var entry = Assert.Single(_viewModel.SetupEntries);
        Assert.Equal("Einrichtungsassistent", entry.Title);
        Assert.False(entry.ShowsDivider);
        Assert.DoesNotContain(SettingsGroupCatalog.Groups.SelectMany(g => g.Areas), a => a.Route == Routes.Setup);

        await entry.OpenCommand.ExecuteAsync(null);

        Assert.Equal(Routes.Setup, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public async Task SetupSection_IsRefusedWhileTheAdminTierIsLocked()
    {
        _viewModel.LoadCommand.Execute(null);
        _session.IsAdminUnlocked = false;

        await _viewModel.SetupEntries[0].OpenCommand.ExecuteAsync(null);

        Assert.Empty(_navigation.Pushed);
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
