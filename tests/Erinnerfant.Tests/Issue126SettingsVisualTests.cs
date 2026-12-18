using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Erinnerfant.Resources.Strings;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>
/// Guards the visual selection cards (pseudo screenshots) of the appearance settings and the direct-open rule of the
/// settings overview (issue #126).
/// </summary>
public class Issue126SettingsVisualTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private readonly FakeSettingsService _settings = new();

    private AppearanceSettingsViewModel CreateViewModel() => new(
        _settings,
        new FakeDynamicColorProvider(),
        new FakeSystemAccessibilityService(),
        Microsoft.Extensions.Logging.Abstractions.NullLogger<AppearanceSettingsViewModel>.Instance);

    private ChoiceGroupViewModel Group(string title) => CreateViewModel().Groups.Single(g => g.Title == title);

    [Fact]
    public void HelpButton_ShowsThreePhonePreviewsWithTheMatchingButtonPosition()
    {
        var group = Group(AppResources.SettingsHelpButtonTitle);

        Assert.True(group.UsesVisualCards);
        Assert.Equal(3, group.VisualColumnCount);
        Assert.All(group.Options, o => Assert.True(o.IsHelpButtonPreview));
        Assert.Equal(
            [HelpButtonStyle.Prominent, HelpButtonStyle.Compact, HelpButtonStyle.Hidden],
            group.Options.Select(o => o.Preview!.HelpStyle));
        Assert.Equal([true, false, false], group.Options.Select(o => o.Preview!.ShowsProminentHelp));
        Assert.Equal([false, true, false], group.Options.Select(o => o.Preview!.ShowsCompactHelp));
    }

    [Fact]
    public void Theme_PreviewsUseTheRealPaletteColorsAndTheDeviceSettingShowsBoth()
    {
        var group = Group(AppResources.SettingsThemeTitle);

        Assert.True(group.UsesVisualCards);
        var light = group.Options.Single(o => Equals(o.Value, ThemeMode.Light)).Preview!;
        var dark = group.Options.Single(o => Equals(o.Value, ThemeMode.Dark)).Preview!;
        var system = group.Options.Single(o => Equals(o.Value, ThemeMode.System)).Preview!;

        Assert.Equal(Palette("LightNormal", "PageBackground"), light.Background);
        Assert.Equal(Palette("LightNormal", "Surface"), light.Surface);
        Assert.Equal(Palette("LightNormal", "Primary"), light.Accent);
        Assert.Equal(Palette("DarkNormal", "PageBackground"), dark.Background);
        Assert.Equal(Palette("DarkNormal", "Primary"), dark.Accent);
        Assert.True(system.IsSplit);
        Assert.Equal(dark.Background, system.Alternate!.Background);
        Assert.True(light.IsSingle);
    }

    [Fact]
    public void Contrast_PreviewsCompareNormalAndHighContrastOutlines()
    {
        var group = Group(AppResources.SettingsContrastTitle);

        Assert.True(group.UsesVisualCards);
        var normal = group.Options.Single(o => Equals(o.Value, ContrastMode.Normal)).Preview!;
        var high = group.Options.Single(o => Equals(o.Value, ContrastMode.High)).Preview!;
        var system = group.Options.Single(o => Equals(o.Value, ContrastMode.System)).Preview!;

        Assert.Equal(Palette("LightNormal", "SurfaceStroke"), normal.Stroke);
        Assert.Equal(Palette("LightHigh", "SurfaceStroke"), high.Stroke);
        Assert.True(high.StrokeThickness > normal.StrokeThickness);
        Assert.True(system.IsSplit);
    }

    [Fact]
    public void TextSize_PreviewsStepTheSampleFromExtraSmallToExtraLarge()
    {
        var group = Group(AppResources.SettingsTextScaleTitle);

        Assert.True(group.UsesVisualCards);
        Assert.Equal(5, group.VisualColumnCount);
        var sizes = group.Options.Select(o => o.Preview!.SampleFontSize).ToList();
        Assert.Equal(sizes.Order(), sizes);
        Assert.Equal(5, sizes.Distinct().Count());
        Assert.Equal(ChoicePreview.BaseSampleFontSize, group.Options.Single(o => Equals(o.Value, TextScale.Normal)).Preview!.SampleFontSize);
        Assert.Equal("Aa", AppResources.SettingsPreviewSampleText);
    }

    [Fact]
    public void OtherAppearanceGroups_StayTextChoicesAndKeepTheAutoReadSetting()
    {
        var groups = CreateViewModel().Groups;

        Assert.All(groups.Where(g => !g.UsesVisualCards), g => Assert.All(g.Options, o => Assert.Null(o.Preview)));
        var autoRead = groups.Single(g => g.Title == AppResources.SettingsAutoReadGameInstructionsTitle);
        Assert.True(autoRead.UsesVerticalList);
        Assert.False((bool)autoRead.Options.Single(o => o.IsSelected).Value);
    }

    [Fact]
    public void ChoosingAVisualCard_SavesTheValueLikeBefore()
    {
        var viewModel = CreateViewModel();
        var help = viewModel.Groups.Single(g => g.Title == AppResources.SettingsHelpButtonTitle);

        help.Options.Single(o => Equals(o.Value, HelpButtonStyle.Compact)).SelectCommand.Execute(null);

        Assert.Equal(HelpButtonStyle.Compact, _settings.Current.HelpButtonStyle);
        Assert.True(help.Options.Single(o => Equals(o.Value, HelpButtonStyle.Compact)).IsSelected);
    }

    [Fact]
    public void VisualCardsGroup_FallsBackToTextWhenAnOptionHasNoPreview()
    {
        var group = new ChoiceGroupViewModel("T", 1, [new Choice("A", 1), new Choice("B", 2), new Choice("C", 3)], _ => { }, preferVisualCards: true);

        Assert.False(group.UsesVisualCards);
        Assert.True(group.UsesVerticalList);
    }

    [Fact]
    public void OnlyTheStartAndAppearanceGroupKeepsAGroupPage_AndItHasTwoAreas()
    {
        var group = Assert.Single(SettingsGroupCatalog.Groups);

        Assert.Equal(SettingsGroups.StartAndAppearance, group.Id);
        Assert.Equal(2, group.Areas.Count);
        Assert.All(
            SettingsGroupCatalog.Sections.SelectMany(s => s.Items).OfType<SettingsGroupItem>(),
            item => Assert.True(item.Group.Areas.Count > 1));
    }

    [Theory]
    [InlineData("Controls/VisualChoiceCard.xaml")]
    [InlineData("Controls/PreviewSwatchView.xaml")]
    [InlineData("Controls/ChoiceOptionsView.xaml")]
    [InlineData("Views/SettingsPage.xaml")]
    [InlineData("Views/AppearanceSettingsPage.xaml")]
    public void VisualMarkup_AvoidsFlexLayoutAndBindingContextWithIsVisibleOnGridChildren(string file)
    {
        var descendants = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file)).Descendants().ToList();

        if (!file.EndsWith("ChoiceOptionsView.xaml", StringComparison.Ordinal))
        {
            Assert.DoesNotContain(descendants, e => e.Name.LocalName == "FlexLayout");
        }

        foreach (var child in descendants.Where(e => e.Name.LocalName is "Grid" || e.Name.LocalName.EndsWith("UniformColumnGrid", StringComparison.Ordinal)).SelectMany(g => g.Elements()))
        {
            Assert.False(
                child.Attribute("BindingContext") is not null && child.Attribute("IsVisible") is not null,
                $"Grid child {child.Name.LocalName} in {file} must not set both BindingContext and IsVisible.");
        }
    }

    [Fact]
    public void VisualChoiceCard_DrawsEveryPreviewWithShapesAndMarksTheSelection()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/VisualChoiceCard.xaml")).Root!;
        var descendants = root.Descendants().ToList();

        Assert.DoesNotContain(descendants, e => e.Name.LocalName == "Image");
        Assert.Contains(descendants, e => (string?)e.Attribute("IsVisible") == "{Binding IsHelpButtonPreview}");
        Assert.Contains(descendants, e => (string?)e.Attribute("IsVisible") == "{Binding IsThemePreview}");
        Assert.Contains(descendants, e => (string?)e.Attribute("IsVisible") == "{Binding IsContrastPreview}");
        Assert.Contains(descendants, e => (string?)e.Attribute("IsVisible") == "{Binding IsTextSizePreview}");
        Assert.Contains(descendants, e => (string?)e.Attribute("IsVisible") == "{Binding Preview.ShowsProminentHelp}");
        Assert.Contains(descendants, e => (string?)e.Attribute("IsVisible") == "{Binding Preview.ShowsCompactHelp}");
        var card = Assert.Single(descendants, e => (string?)e.Attribute("Style") == "{StaticResource VisualChoiceCardBorder}");
        Assert.Equal("{Binding AccessibleName}", (string?)card.Attribute("SemanticProperties.Description"));
        Assert.Equal("{Binding SelectCommand}", (string?)Assert.Single(card.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer").Attribute("Command"));
        Assert.Contains(card.Descendants(), e => e.Name.LocalName == "DataTrigger" && (string?)e.Attribute("Binding") == "{Binding IsSelected}");

        var options = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/ChoiceOptionsView.xaml")).Root!;
        var visual = Assert.Single(options.Descendants(), e => e.Name.LocalName == "UniformColumnGrid");
        Assert.Equal("{Binding UsesVisualCards}", (string?)visual.Attribute("IsVisible"));
        Assert.Single(visual.Descendants(), e => e.Name.LocalName == "VisualChoiceCard");
    }

    private static string Palette(string file, string key)
    {
        var root = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Themes", file + ".xaml")).Root!;
        return (string)root.Elements().Single(e => (string?)e.Attribute(X + "Key") == key).Value;
    }
}
