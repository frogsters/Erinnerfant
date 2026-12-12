using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Proactive;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Guards the single-row layout of 3 to 5 options on the admin settings pages (issue #39) and that nothing else changes.</summary>
public class SegmentedChoiceRowTests
{
    private static readonly string[] SegmentedAppearanceTitles =
    [
        AppResources.SettingsThemeTitle,
        AppResources.SettingsContrastTitle,
        AppResources.SettingsTextScaleTitle,
        AppResources.SettingsHelpButtonTitle
    ];

    private readonly FakeSettingsService _settings = new();

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    public void OptedInGroup_UsesARowOnlyForThreeToFiveOptions(int optionCount, bool expectedRow)
    {
        var group = Group(optionCount, preferSegmentedRow: true);

        Assert.Equal(expectedRow, group.UsesSegmentedRow);
        Assert.Equal(!expectedRow, group.UsesVerticalList);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(5)]
    public void GroupWithoutOptIn_StaysAVerticalList(int optionCount)
    {
        var group = Group(optionCount, preferSegmentedRow: false);

        Assert.False(group.UsesSegmentedRow);
        Assert.True(group.UsesVerticalList);
    }

    [Fact]
    public void Option_WithoutAShortTitle_ShowsItsFullTitleAndKeepsItForScreenReaders()
    {
        var option = new ChoiceGroupViewModel("T", 1, [new Choice("Hell", 1), new Choice("Dunkel", 2), new Choice("Auto", 3)], _ => { }, preferSegmentedRow: true).Options[0];

        Assert.Equal("Hell", option.ShortTitle);
        Assert.Equal($"Hell, {AppResources.CommonSelectedHint}", option.AccessibleName);
    }

    [Fact]
    public void AppearancePage_ShowsThemeContrastTextSizeAndHelpButtonAsRows()
    {
        var groups = CreateAppearance().Groups;

        Assert.Equal(
            SegmentedAppearanceTitles.Order(),
            groups.Where(g => g.UsesSegmentedRow).Select(g => g.Title).Order());
    }

    [Fact]
    public void AppearancePage_KeepsEveryTwoOptionGroupVertical_IncludingTheSimpleView()
    {
        var groups = CreateAppearance().Groups;

        var simpleView = groups.Single(g => g.Title == AppResources.SettingsSimpleViewTitle);
        Assert.Equal(2, simpleView.Options.Count);
        Assert.All(groups.Where(g => g.Options.Count == 2), g => Assert.True(g.UsesVerticalList));
        Assert.True(simpleView.UsesVerticalList);
    }

    [Fact]
    public void AppearanceRows_HaveShortLabelsAndTheFullNamesForScreenReaders()
    {
        var groups = CreateAppearance().Groups.ToDictionary(g => g.Title);

        AssertLabels(groups[AppResources.SettingsThemeTitle], ["Gerät", "Hell", "Dunkel"], ["Wie das Gerät", "Hell", "Dunkel"]);
        AssertLabels(groups[AppResources.SettingsContrastTitle], ["Gerät", "Normal", "Hoch"], ["Wie das Gerät", "Normal", "Hoch"]);
        AssertLabels(
            groups[AppResources.SettingsTextScaleTitle],
            ["XS", "S", "M", "L", "XL"],
            ["Sehr klein", "Klein", "Normal", "Groß", "Sehr groß"]);
        AssertLabels(
            groups[AppResources.SettingsHelpButtonTitle],
            ["Auffällig", "Dezent", "Aus"],
            [AppResources.HelpButtonProminent, AppResources.HelpButtonCompact, AppResources.HelpButtonHidden]);
    }

    [Fact]
    public void ChoosingASegment_SavesItLikeAListEntry()
    {
        var group = CreateAppearance().Groups.Single(g => g.Title == AppResources.SettingsTextScaleTitle);

        group.Options[4].SelectCommand.Execute(null);

        Assert.Equal(TextScale.ExtraLarge, _settings.Current.TextScale);
        Assert.True(group.Options[4].IsSelected);
    }

    [Fact]
    public void ProactivePage_ShowsTheReminderChannelAndTheThresholdsAsRows()
    {
        var viewModel = CreateProactive();

        Assert.True(viewModel.ReminderGroup.UsesSegmentedRow);
        AssertLabels(
            viewModel.ReminderGroup,
            ["Beides", "Meldung", "Karte"],
            [AppResources.CallReminderChannelBoth, AppResources.CallReminderChannelNotification, AppResources.CallReminderChannelCard]);
        Assert.All(viewModel.Groups, g => Assert.True(g.UsesSegmentedRow));
        Assert.Equal(["30 s", "45 s", "60 s", "90 s", "120 s"], viewModel.Groups[0].Options.Select(o => o.ShortTitle));
        Assert.Equal(["2 min", "5 min", "10 min", "15 min"], viewModel.Groups[1].Options.Select(o => o.ShortTitle));
        Assert.Equal(["1 km", "2 km", "3 km", "5 km"], viewModel.Groups[2].Options.Select(o => o.ShortTitle));
        Assert.Equal("30 Sekunden", viewModel.Groups[0].Options[0].Title);
    }

    [Fact]
    public void ProactivePage_KeepsTheTwoOptionDemoModeVertical()
    {
        Assert.True(CreateProactive().DemoGroup.UsesVerticalList);
    }

    [Fact]
    public void ProactiveThreshold_WithAnOddStoredValue_FallsBackToTheListBecauseItHasSixOptions()
    {
        _settings.Save(new AppSettings(MinimumCallSeconds: 75));

        var group = CreateProactive().Groups[0];

        Assert.Equal(6, group.Options.Count);
        Assert.True(group.UsesVerticalList);
    }

    [Fact]
    public void KioskPage_KeepsItsTwoOptionGroupsVertical()
    {
        var viewModel = new KioskSettingsViewModel(_settings, new FakeKioskService(), new FakeAdminSession(), NullLogger<KioskSettingsViewModel>.Instance);

        Assert.True(viewModel.StartGroup.UsesVerticalList);
        Assert.True(viewModel.LauncherGroup.UsesVerticalList);
    }

    [Fact]
    public void DashboardWidgetSettings_KeepTheTwoOptionLayoutsVertical()
    {
        var viewModel = new DashboardWidgetSettingsViewModel(
            new FakeDashboardWidgetSettingsService(),
            new DashboardViewModelTests.StubContactService([], null),
            new DashboardViewModelTests.StubPlaceService([]),
            new FakeFeatureFlagService(),
            new FakeAdminSession(),
            NullLogger<DashboardWidgetSettingsViewModel>.Instance);

        Assert.All(
            new[] { viewModel.ContactsLayoutGroup, viewModel.PlacesLayoutGroup, viewModel.ListsLayoutGroup },
            g => Assert.True(g.UsesVerticalList));
    }

    [Fact]
    public void SeniorFacingPages_NeverUseTheSegmentedRow()
    {
        var adminPages = new[]
        {
            "AppearanceSettingsPage.xaml", "ProactiveSettingsPage.xaml", "PhotoSettingsPage.xaml",
            "KioskSettingsPage.xaml", "DashboardWidgetSettingsPage.xaml", "AdminDashboardPage.xaml"
        };
        var seniorPages = Directory.GetFiles(EdgeToEdgeConfigurationTests.MarkupPath("Views"), "*.xaml")
            .Where(file => !adminPages.Contains(Path.GetFileName(file)))
            .ToList();

        Assert.Contains(seniorPages, file => Path.GetFileName(file) == "ContactEditPage.xaml");
        Assert.DoesNotContain(
            seniorPages,
            file => File.ReadAllText(file).Contains("ChoiceOptionsView", StringComparison.Ordinal)
                || File.ReadAllText(file).Contains("ChoiceSegmentTemplate", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("Views/AppearanceSettingsPage.xaml")]
    [InlineData("Views/ProactiveSettingsPage.xaml")]
    [InlineData("Views/PhotoSettingsPage.xaml")]
    [InlineData("Views/KioskSettingsPage.xaml")]
    [InlineData("Views/DashboardWidgetSettingsPage.xaml")]
    public void AdminSettingsPages_RenderTheirChoiceGroupsThroughTheSharedOptionsView(string page)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(page)).Root!;

        Assert.Contains(root.Descendants(), e => e.Name.LocalName == "ChoiceOptionsView");
        Assert.DoesNotContain(root.Descendants(), e => (string?)e.Attribute("BindableLayout.ItemTemplate") == "{StaticResource ChoiceOptionTemplate}");
    }

    [Fact]
    public void OptionsView_ShowsEitherTheVerticalListOrOneEqualWidthRow()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/ChoiceOptionsView.xaml")).Root!;
        var list = Assert.Single(root.Descendants(), e => e.Name.LocalName == "VerticalStackLayout");
        var row = Assert.Single(root.Descendants(), e => e.Name.LocalName == "FlexLayout");

        Assert.Equal("{Binding UsesVerticalList}", (string?)list.Attribute("IsVisible"));
        Assert.Equal("{StaticResource ChoiceOptionTemplate}", (string?)list.Attribute("BindableLayout.ItemTemplate"));
        Assert.Equal("Row", (string?)row.Attribute("Direction"));
        Assert.Equal("NoWrap", (string?)row.Attribute("Wrap"));
        Assert.Equal("{Binding UsesSegmentedRow}", (string?)row.Attribute("IsVisible"));
        Assert.Equal("{Binding Options}", (string?)row.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{StaticResource ChoiceSegmentTemplate}", (string?)row.Attribute("BindableLayout.ItemTemplate"));
    }

    [Fact]
    public void SegmentTemplate_SharesTheRowEquallyKeepsATapTargetAndAnnouncesTheFullName()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var template = Assert.Single(root.Descendants(), e => e.Name.LocalName == "DataTemplate" && e.Attributes().Any(a => a.Name.LocalName == "Key" && a.Value == "ChoiceSegmentTemplate"));
        var segment = Assert.Single(template.Elements(), e => e.Name.LocalName == "Border");

        Assert.Equal("1", (string?)segment.Attribute("FlexLayout.Grow"));
        Assert.Equal("0", (string?)segment.Attribute("FlexLayout.Basis"));
        Assert.Equal("{StaticResource OptionBorder}", (string?)segment.Attribute("Style"));
        Assert.Equal("{Binding AccessibleName}", (string?)segment.Attribute("SemanticProperties.Description"));
        Assert.Contains(segment.Descendants(), e => (string?)e.Attribute("Text") == "{Binding ShortTitle}" && (string?)e.Attribute("LineBreakMode") == "NoWrap");
        Assert.Contains(segment.Descendants(), e => (string?)e.Attribute("Value") == "{DynamicResource OnPrimary}");
    }

    private static void AssertLabels(ChoiceGroupViewModel group, string[] shortTitles, string[] fullTitles)
    {
        Assert.Equal(shortTitles, group.Options.Select(o => o.ShortTitle));
        Assert.Equal(fullTitles, group.Options.Select(o => o.Title));
        Assert.All(group.Options, o => Assert.StartsWith(o.Title, o.AccessibleName, StringComparison.Ordinal));
    }

    private static ChoiceGroupViewModel Group(int optionCount, bool preferSegmentedRow) => new(
        "Title",
        0,
        Enumerable.Range(0, optionCount).Select(i => new Choice($"Option {i}", i)),
        _ => { },
        preferSegmentedRow: preferSegmentedRow);

    private AppearanceSettingsViewModel CreateAppearance() => new(
        _settings, new FakeDynamicColorProvider(), new FakeSystemAccessibilityService(), NullLogger<AppearanceSettingsViewModel>.Instance);

    private ProactiveSettingsViewModel CreateProactive() => new(
        _settings, new FakeNavigation(), new ProactiveWorkerOptions(), new FakeAdminSession(), NullLogger<ProactiveSettingsViewModel>.Instance);
}
