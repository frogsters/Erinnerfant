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

/// <summary>
/// Guards the settings overview with its separate thematic cards and direct rows (issue #126, formerly the groups of
/// issue #74) and the remaining group page.
/// </summary>
public partial class SettingsViewModelTests
{
    /// <summary>Admin pages that are opened from within a settings area instead of from the overview.</summary>
    private static readonly string[] DetailPages =
        [Routes.Settings, Routes.SettingsGroup, Routes.PersonEdit, Routes.PlaceEdit, Routes.VehicleEdit, Routes.ContactEdit, Routes.ScoringRecords, Routes.GalleryManagement, Routes.GalleryEdit];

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

    private async Task LoadAsync() => await _viewModel.LoadCommand.ExecuteAsync(null);

    private SettingsSectionViewModel Section(string title) => _viewModel.Sections.Single(s => s.Title == title);

    private SettingsEntryViewModel Row(string title) => _viewModel.Sections.SelectMany(s => s.Entries).Single(e => e.Title == title);

    [Fact]
    public async Task Load_ShowsFiveThematicCardsWithTheirHeaders()
    {
        await LoadAsync();

        Assert.Equal(
            ["Person & Startseite", "Alltag & Inhalte", "Auswertungen", "Sicherheit & Gerät", "Einrichtung & Test"],
            _viewModel.Sections.Select(s => s.Title));
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public async Task Cards_ListTheirAreasInTheAgreedOrder()
    {
        await LoadAsync();

        Assert.Equal(["Profilangaben", "Startseite & Darstellung", "Funktionen"], Section("Person & Startseite").Entries.Select(e => e.Title));
        Assert.Equal(
            ["Kontakte", "Orte", "Fotos", "Nachrichten", "Schnellstart", "Hinweise"],
            Section("Alltag & Inhalte").Entries.Select(e => e.Title));
        Assert.Equal(["Spiele-Kennzahlen", "Trainings-Kennzahlen"], Section("Auswertungen").Entries.Select(e => e.Title));
        Assert.Equal(["PIN & Personen", "Notfall", "App fixieren", "Berechtigungen"], Section("Sicherheit & Gerät").Entries.Select(e => e.Title));
        Assert.Equal(["Einrichtungsassistent", "Fähigkeiten neu einschätzen", "Demo", "Datenschutzerklärung"], Section("Einrichtung & Test").Entries.Select(e => e.Title));
    }

    [Fact]
    public void Sections_CoverEveryAdminAreaExactlyOnceSoNoSettingIsLost()
    {
        var areas = AdminRoutes.All.Except(DetailPages).Order(StringComparer.Ordinal);
        var listed = SettingsGroupCatalog.AllAreas.Select(a => a.Route).ToList();

        // AdminDashboard (games/training, issue #83) and Setup (full assistant / capability reassessment, issue #129) each appear twice with distinct query parameters.
        Assert.Equal(listed.Distinct().Count() + 2, listed.Count);
        Assert.Equal(2, listed.Count(r => r == Routes.AdminDashboard));
        Assert.Equal(2, listed.Count(r => r == Routes.Setup));
        Assert.Equal(areas, listed.Distinct().Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Rows_ShowDescriptionsIconsAndDividersExceptAfterTheLastRowOfACard()
    {
        await LoadAsync();

        Assert.Equal("Darstellung • Startseite", Row("Startseite & Darstellung").Subtitle);
        Assert.All(_viewModel.Sections.SelectMany(s => s.Entries), row =>
        {
            Assert.False(string.IsNullOrWhiteSpace(row.Subtitle));
            Assert.False(string.IsNullOrWhiteSpace(row.Glyph));
            Assert.Contains(row.Title, row.AccessibleName, StringComparison.Ordinal);
        });
        Assert.All(_viewModel.Sections, section =>
        {
            Assert.All(section.Entries.SkipLast(1), row => Assert.True(row.ShowsDivider));
            Assert.False(section.Entries[^1].ShowsDivider);
        });
    }

    [Fact]
    public async Task Load_RebuildsTheCardsWithoutDuplicates()
    {
        await LoadAsync();
        await LoadAsync();

        Assert.Equal(5, _viewModel.Sections.Count);
        Assert.Equal(19, _viewModel.Sections.Sum(s => s.Entries.Count));
    }

    [Theory]
    [InlineData("Profilangaben", Routes.AdminProfile)]
    [InlineData("Funktionen", Routes.FeatureSettings)]
    [InlineData("Einrichtungsassistent", Routes.Setup)]
    [InlineData("Demo", Routes.DemoSettings)]
    [InlineData("Orte", Routes.Places)]
    [InlineData("Berechtigungen", Routes.PermissionsSettings)]
    public async Task SingleAreaRows_OpenTheirPageDirectlyWithoutAnIntermediateGroupPage(string title, string route)
    {
        await LoadAsync();

        await Row(title).OpenCommand.ExecuteAsync(null);

        Assert.Equal(route, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public async Task MetricsRows_OpenTheKeyFigurePageOnTheirOwnSection()
    {
        await LoadAsync();

        await Row("Spiele-Kennzahlen").OpenCommand.ExecuteAsync(null);
        await Row("Trainings-Kennzahlen").OpenCommand.ExecuteAsync(null);

        Assert.Equal(AdminMetricsSections.Games, _navigation.Pushed[0].Parameters![AdminMetricsSections.QueryKey]);
        Assert.Equal(AdminMetricsSections.Training, _navigation.Pushed[1].Parameters![AdminMetricsSections.QueryKey]);
        Assert.All(_navigation.Pushed, p => Assert.Equal(Routes.AdminDashboard, p.Route));
    }

    [Fact]
    public async Task StartAndAppearanceRow_OpensItsGroupPageWithBothAreas()
    {
        await LoadAsync();

        await Row("Startseite & Darstellung").OpenCommand.ExecuteAsync(null);

        var pushed = Assert.Single(_navigation.Pushed);
        Assert.Equal(Routes.SettingsGroup, pushed.Route);
        Assert.Equal(SettingsGroups.StartAndAppearance, pushed.Parameters![SettingsGroups.QueryKey]);

        var group = CreateGroup(SettingsGroups.StartAndAppearance);
        Assert.Equal("Startseite & Darstellung", group.Title);
        Assert.Equal(["Darstellung", "Startseite"], group.Entries.Select(e => e.Title));
    }

    [Fact]
    public async Task OpeningARow_IsRefusedWhileTheAdminTierIsLocked()
    {
        await LoadAsync();
        _session.IsAdminUnlocked = false;

        foreach (var row in _viewModel.Sections.SelectMany(s => s.Entries))
        {
            await row.OpenCommand.ExecuteAsync(null);
        }

        Assert.Empty(_navigation.Pushed);
    }

    [Fact]
    public async Task GroupPage_OpensTheExistingAreaPage()
    {
        var group = CreateGroup(SettingsGroups.StartAndAppearance);

        await group.Entries.Single(e => e.Title == "Startseite").OpenCommand.ExecuteAsync(null);

        Assert.Equal(Routes.DashboardWidgetSettings, Assert.Single(_navigation.Pushed).Route);
    }

    [Fact]
    public void GroupPage_ReportsAnUnknownOrRetiredGroup()
    {
        Assert.True(CreateGroup("unknown").HasError);
        var retired = CreateGroup("security");

        Assert.True(retired.HasError);
        Assert.Empty(retired.Entries);
    }

    [Theory]
    [InlineData(FeatureNames.EmergencyHelp, "Sicherheit & Gerät", "Notfall")]
    [InlineData(FeatureNames.Places, "Alltag & Inhalte", "Orte")]
    [InlineData(FeatureNames.Contacts, "Alltag & Inhalte", "Kontakte")]
    public async Task Cards_HideTheRowsOfDisabledFeatures(string feature, string section, string title)
    {
        _features.Disabled.Add(feature);

        await LoadAsync();

        Assert.DoesNotContain(title, Section(section).Entries.Select(e => e.Title));
        Assert.NotEmpty(Section(section).Entries);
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
        Assert.All(SettingsGroupCatalog.AllAreas, area => Assert.Contains(area.Route, registered));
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
