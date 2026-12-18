using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Metrics;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The admin overview starts with the profile information, the former "Spiele &amp; Training" group is split into a games
/// group and a training group, the profile answers have their own page and the period filter sits as compact chips
/// directly above the curve (issue #83).
/// </summary>
public sealed class Issue83AdminMetricsSplitTests
{
    private readonly FakeAdminSession _session = new() { IsAdminUnlocked = true };
    private readonly FakeNavigation _navigation = new();

    private SettingsGroupViewModel Group(string id)
    {
        var group = new SettingsGroupViewModel(_session, new FakeFeatureFlagService(), _navigation, NullLogger<SettingsGroupViewModel>.Instance);
        group.ApplyQuery(new Dictionary<string, object> { [SettingsGroups.QueryKey] = id });
        group.LoadCommand.Execute(null);
        return group;
    }

    private static AdminDashboardViewModel Dashboard(string? section = null)
    {
        var viewModel = new AdminDashboardViewModel(new AdminMetricsTests.MetricsStub(), new FakeAdminSession { IsAdminUnlocked = true }, NullLogger<AdminDashboardViewModel>.Instance);
        if (section is not null)
        {
            viewModel.ApplyQuery(new Dictionary<string, object> { [AdminMetricsSections.QueryKey] = section });
        }

        return viewModel;
    }

    private SettingsViewModel Overview()
    {
        var viewModel = new SettingsViewModel(_session, new FakeFeatureFlagService(), _navigation, NullLogger<SettingsViewModel>.Instance);
        viewModel.LoadCommand.Execute(null);
        return viewModel;
    }

    [Fact]
    public void Catalog_StartsWithThePersonCardAndCombinesGamesAndTrainingInTheEvaluations()
    {
        Assert.Equal([SettingsGroups.StartAndAppearance], SettingsGroupCatalog.Groups.Select(g => g.Id));
        Assert.Equal(
            [SettingsSections.PersonAndStart, SettingsSections.Everyday, SettingsSections.Evaluations, SettingsSections.Security, SettingsSections.SetupAndTest],
            SettingsGroupCatalog.Sections.Select(s => s.Id));

        var overview = Overview();
        Assert.Equal("Profilangaben", overview.Sections[0].Entries[0].Title);
        var evaluations = overview.Sections.Single(s => s.Title == AppResources.SettingsSectionEvaluations);
        Assert.Equal(["Spiele-Kennzahlen", "Trainings-Kennzahlen"], evaluations.Entries.Select(e => e.Title));
        Assert.Equal("Auswertungen", AppResources.SettingsSectionEvaluations);
    }

    [Fact]
    public async Task GamesTrainingAndProfileEntries_OpenTheirPagesDirectlyFromTheOverview()
    {
        var overview = Overview();
        var rows = overview.Sections.SelectMany(s => s.Entries).ToList();

        await rows.Single(e => e.Title == "Spiele-Kennzahlen").OpenCommand.ExecuteAsync(null);
        await rows.Single(e => e.Title == "Trainings-Kennzahlen").OpenCommand.ExecuteAsync(null);
        await rows.Single(e => e.Title == "Profilangaben").OpenCommand.ExecuteAsync(null);

        Assert.Equal(3, _navigation.Pushed.Count);
        Assert.Equal(Routes.AdminDashboard, _navigation.Pushed[0].Route);
        Assert.Equal(AdminMetricsSections.Games, _navigation.Pushed[0].Parameters![AdminMetricsSections.QueryKey]);
        Assert.Equal(Routes.AdminDashboard, _navigation.Pushed[1].Route);
        Assert.Equal(AdminMetricsSections.Training, _navigation.Pushed[1].Parameters![AdminMetricsSections.QueryKey]);
        Assert.Equal(Routes.AdminProfile, _navigation.Pushed[2].Route);
        Assert.True(AdminRoutes.Contains(Routes.AdminProfile));
    }

    [Fact]
    public void Sections_ShareTheKeyFiguresWithoutOverlapAndTogetherHoldAllOfThem()
    {
        var games = AdminMetricsSections.MetricsOf(AdminMetricsSections.Games);
        var training = AdminMetricsSections.MetricsOf(AdminMetricsSections.Training);

        Assert.Empty(games.Intersect(training));
        Assert.Equal(Enum.GetValues<MetricKind>().Order(), games.Concat(training).Order());
        Assert.Equal(Enum.GetValues<MetricKind>().Order(), AdminMetricsSections.MetricsOf(null).Order());
        Assert.Equal(MetricKind.GameMinutes, games[0]);
        Assert.All(CognitiveMetricCalculator.Kinds, kind => Assert.Contains(kind, games));
        Assert.DoesNotContain(MetricKind.GameMinutes, training);
    }

    [Fact]
    public void GamesSection_StartsWithPlayTimeAndShowsTheRelativePerformance()
    {
        var viewModel = Dashboard(AdminMetricsSections.Games);

        Assert.Equal(AppResources.AdminGameMetricsTitle, viewModel.Title);
        Assert.Equal(MetricKind.GameMinutes, viewModel.Metric);
        Assert.Equal(AppResources.MetricGameMinutes, viewModel.Metrics[0].Title);
        Assert.True(viewModel.ShowsMetricChoice);
        Assert.True(viewModel.ShowsRelativePerformance);
    }

    [Fact]
    public async Task TrainingSection_ShowsTheEverydayFiguresWithoutTheGamesPerformance()
    {
        var viewModel = Dashboard(AdminMetricsSections.Training);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.AdminTrainingMetricsTitle, viewModel.Title);
        Assert.Equal(MetricKind.Activity, viewModel.Metric);
        Assert.Equal(
            [AppResources.MetricActivity, AppResources.MetricCalls, AppResources.MetricPlaces, AppResources.MetricDiary],
            viewModel.Metrics.Select(o => o.Title));
        Assert.True(viewModel.ShowsMetricChoice);
        Assert.False(viewModel.ShowsRelativePerformance);
        Assert.False(viewModel.HasRelativePerformance);
        Assert.False(viewModel.IsRelativePerformanceEmpty);
    }

    [Fact]
    public void WithoutASection_TheKeyFigurePageKeepsItsOriginalTitleAndAllFigures()
    {
        var viewModel = Dashboard();

        Assert.Equal(AppResources.AdminDashboardTitle, viewModel.Title);
        Assert.Equal(Enum.GetValues<MetricKind>().Length, viewModel.Metrics.Count);
    }

    [Fact]
    public void KeyFigurePage_NoLongerShowsTheProfileAnswers()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/AdminDashboardPage.xaml")).Root!;

        Assert.DoesNotContain(root.Descendants(), e => (string?)e.Attribute(XNamespace.Get("http://schemas.microsoft.com/winfx/2009/xaml") + "Name") == "ProfileAnswersSection");
        Assert.DoesNotContain("ProfileAnswers", root.ToString(), StringComparison.Ordinal);
        Assert.Contains(root.Descendants(), e => (string?)e.Attribute("IsVisible") == "{Binding ShowsRelativePerformance}");
    }

    [Fact]
    public void ProfilePage_ShowsTheCollectedProfileAnswersInAOneUiCard()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/AdminProfilePage.xaml")).Root!;

        Assert.Equal("{x:Static strings:AppResources.AdminProfileTitle}", (string?)root.Attribute("Title"));
        Assert.Contains(root.Descendants(), e => (string?)e.Attribute("Style") == "{StaticResource SettingsGroupCard}");
        Assert.Contains(root.Descendants(), e => (string?)e.Attribute("BindableLayout.ItemsSource") == "{Binding ProfileAnswers}");
        Assert.Contains(root.Descendants(), e => e.Name.LocalName == "SettingsSizes");
    }

    [Fact]
    public void PeriodChips_AreCompactPillsWithAHighlightedSelectionAndAReasonableTapTarget()
    {
        XNamespace x = "http://schemas.microsoft.com/winfx/2009/xaml";
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var style = Assert.Single(root.Elements(), e => (string?)e.Attribute(x + "Key") == "MetricChipBorder");
        var setters = style.Elements().ToDictionary(e => (string)e.Attribute("Property")!, e => (string)e.Attribute("Value")!);
        var template = Assert.Single(root.Elements(), e => (string?)e.Attribute(x + "Key") == "MetricChipTemplate");
        var chip = Assert.Single(template.Elements(), e => e.Name.LocalName == "Border");

        Assert.Equal("48", setters["MinimumHeightRequest"]);
        Assert.StartsWith("RoundRectangle", setters["StrokeShape"], StringComparison.Ordinal);
        Assert.True(int.Parse(setters["StrokeShape"].Split(' ')[1]) >= 20, "The chips are pill-shaped.");
        Assert.Null(chip.Attribute("FlexLayout.Grow"));
        Assert.Equal("{StaticResource MetricChipBorder}", (string?)chip.Attribute("Style"));
        Assert.Contains(chip.Descendants(), e => e.Name.LocalName == "DataTrigger" && (string?)e.Attribute("Value") == "True"
            && e.Elements().Any(s => (string?)s.Attribute("Value") == "{DynamicResource Primary}"));
    }
}
