using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the typography hierarchy of the start page (issue #68): a larger greeting and smaller accent section markers with a line above.</summary>
public class Issue68TypographyTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private const string MainPage = "Views/MainPage.xaml";

    [Fact]
    public void Greeting_IsOneStepLargerAndKeepsTheNormalTextColor()
    {
        var greeting = Assert.Single(MainPageElements(), e => (string?)e.Attribute("Text") == "{Binding Greeting}");
        var style = Assert.IsType<string>(StyleOf(greeting));

        Assert.Equal("DashboardGreetingLabel", style);
        Assert.Equal("{StaticResource HeadlineLabel}", (string?)XamlStyles.Find(style).Attribute("BasedOn"));
        Assert.Equal("{DynamicResource FontSizeHeadline}", Setter(XamlStyles.Find("HeadlineLabel"), "FontSize"));
        Assert.Equal("{DynamicResource TextPrimary}", Setter(XamlStyles.Find(style), "TextColor"));

        var fonts = ThemeSizeResources.FontSizes();
        Assert.True(fonts["FontSizeHeadline"] > fonts["FontSizeSubheadline"]);
    }

    [Fact]
    public void SectionTitles_AreOneStepSmallerThanBeforeAndUseTheAccentColor()
    {
        var style = XamlStyles.Find("DashboardSectionTitleLabel");

        Assert.Equal("{StaticResource SubheadlineLabel}", (string?)style.Attribute("BasedOn"));
        Assert.Equal("{DynamicResource FontSizeBody}", Setter(style, "FontSize"));
        Assert.Equal("{DynamicResource Primary}", Setter(style, "TextColor"));

        var fonts = ThemeSizeResources.FontSizes();
        Assert.True(fonts["FontSizeBody"] < fonts["FontSizeSubheadline"]);
        Assert.True(fonts["FontSizeHeadline"] > fonts["FontSizeBody"]);
    }

    [Fact]
    public void EverySectionTitleOfTheStartPage_HasAnAccentDividerDirectlyAboveIt()
    {
        var elements = MainPageElements();
        var titles = elements.Where(e => (string?)e.Attribute("Style") == "{StaticResource DashboardSectionTitleLabel}").ToList();

        Assert.Equal(6, titles.Count);
        foreach (var title in titles)
        {
            var divider = DividerBefore(title);
            Assert.NotNull(divider);
            var section = title.Parent!;
            if (section.Attribute("IsVisible") is { } visible && divider!.Parent == section.Parent)
            {
                Assert.Equal((string?)visible, (string?)divider.Attribute("IsVisible"));
            }
        }
    }

    [Theory]
    [InlineData("ContactsSection")]
    [InlineData("PlacesSection")]
    [InlineData("ListsSection")]
    [InlineData("AppsSection")]
    public void StartPageSections_StartWithTheirTitleBeneathTheDivider(string section)
    {
        var layout = Assert.Single(MainPageElements(), e => (string?)e.Attribute(X + "Name") == section);
        var first = layout.Elements().First();

        Assert.Equal("{StaticResource DashboardSectionTitleLabel}", (string?)first.Attribute("Style"));
        Assert.Equal("Level2", (string?)first.Attribute("SemanticProperties.HeadingLevel"));
    }

    [Fact]
    public void Divider_IsATwoDpAccentLineRunningEdgeToEdge()
    {
        var style = XamlStyles.Find("DashboardSectionDivider");

        Assert.Equal("BoxView", (string?)style.Attribute("TargetType"));
        Assert.Equal("2", Setter(style, "HeightRequest"));
        Assert.Equal("{DynamicResource Primary}", Setter(style, "Color"));
        Assert.Equal("Fill", Setter(style, "HorizontalOptions"));
        Assert.Equal("{DynamicResource DashboardSectionDividerMargin}", Setter(style, "Margin"));

        var margin = ThemeSizeResources.Spacing()["DashboardSectionDividerMargin"];
        var padding = ThemeSizeResources.Spacing()["PagePadding"];
        Assert.Equal(-padding[0], margin[0]);
        Assert.Equal(-padding[2], margin[2]);
        Assert.True(margin[1] > 0 && margin[3] > 0);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall)]
    [InlineData(TextScale.Small)]
    [InlineData(TextScale.Normal)]
    [InlineData(TextScale.Large)]
    [InlineData(TextScale.ExtraLarge)]
    public void DividerBleed_MatchesThePagePaddingAtEveryTextSize(TextScale scale)
    {
        // Mirrors ScaledResources: a negative margin keeps its sign and scales with the magnitude of the padding it cancels.
        var factor = SizeScaler.GetSpacingScale(scale);
        var padding = SizeScaler.ScaleSpacing(ThemeSizeResources.Spacing()["PagePadding"][0], factor);
        var bleed = -SizeScaler.ScaleSpacing(-ThemeSizeResources.Spacing()["DashboardSectionDividerMargin"][0], factor);

        Assert.Equal(-padding, bleed);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall)]
    [InlineData(TextScale.Small)]
    [InlineData(TextScale.Normal)]
    [InlineData(TextScale.Large)]
    [InlineData(TextScale.ExtraLarge)]
    public void Hierarchy_KeepsGreetingAboveSectionTitlesAtEveryTextSize(TextScale scale)
    {
        var factor = ThemeResolver.GetFontScale(scale);
        var fonts = ThemeSizeResources.FontSizes();
        var greeting = SizeScaler.ScaleFontSize(fonts["FontSizeHeadline"], factor);
        var title = SizeScaler.ScaleFontSize(fonts["FontSizeBody"], factor);

        Assert.True(greeting > title);
        Assert.True(greeting > SizeScaler.ScaleFontSize(fonts["FontSizeSubheadline"], factor));
        Assert.True(title < SizeScaler.ScaleFontSize(fonts["FontSizeSubheadline"], factor));
    }

    /// <summary>The divider directly before the title, or before the section layout that starts with the title.</summary>
    private static XElement? DividerBefore(XElement title)
    {
        var candidate = title.ElementsBeforeSelf().LastOrDefault() ?? (title.Parent!.Elements().First() == title ? title.Parent.ElementsBeforeSelf().LastOrDefault() : null);
        return candidate is not null && candidate.Name.LocalName == "BoxView" && (string?)candidate.Attribute("Style") == "{StaticResource DashboardSectionDivider}"
            ? candidate
            : null;
    }

    private static string? StyleOf(XElement element) => ((string?)element.Attribute("Style"))?.Replace("{StaticResource ", string.Empty).TrimEnd('}');

    private static string? Setter(XElement style, string property) =>
        (string?)style.Elements().SingleOrDefault(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == property)?.Attribute("Value");

    private static List<XElement> MainPageElements() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(MainPage)).Descendants().ToList();
}
