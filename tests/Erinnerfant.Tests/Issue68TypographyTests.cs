using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the typography hierarchy of the start page (issue #68): smaller accent section markers with a line above (shared SectionHeaderView since issue #71).</summary>
public class Issue68TypographyTests
{
    [Fact]
    public void SectionTitles_AreSmallerThanBeforeInUppercaseAndUseTheAccentColor()
    {
        var style = XamlStyles.Find("DashboardSectionTitleLabel");

        Assert.Equal("{StaticResource SubheadlineLabel}", (string?)style.Attribute("BasedOn"));
        Assert.Equal("{DynamicResource FontSizeCaption}", Setter(style, "FontSize"));
        Assert.Equal("Uppercase", Setter(style, "TextTransform"));
        Assert.Equal("{DynamicResource Primary}", Setter(style, "TextColor"));

        var fonts = ThemeSizeResources.FontSizes();
        Assert.True(fonts["FontSizeCaption"] < fonts["FontSizeBody"]);
        Assert.True(fonts["FontSizeBody"] < fonts["FontSizeSubheadline"]);
        Assert.True(fonts["FontSizeHeadline"] > fonts["FontSizeBody"]);
    }

    [Fact]
    public void Divider_IsAOneDpFaintLineRunningEdgeToEdge()
    {
        var style = XamlStyles.Find("DashboardSectionDivider");

        Assert.Equal("BoxView", (string?)style.Attribute("TargetType"));
        Assert.Equal("1", Setter(style, "HeightRequest"));
        Assert.Equal("{DynamicResource DashboardSectionDividerColor}", Setter(style, "Color"));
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

    private static string? Setter(XElement style, string property) =>
        (string?)style.Elements().SingleOrDefault(e => e.Name.LocalName == "Setter" && (string?)e.Attribute("Property") == property)?.Attribute("Value");
}
