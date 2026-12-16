using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Guards the start page layout per text size tier of issue #80.</summary>
public class Issue80StartPageLayoutTests
{
    private static readonly TextScale[] AllScales = Enum.GetValues<TextScale>();

    [Fact]
    public void ActionButtons_AreCompactInTheSmallTiersAndNeverBelowTheTouchTarget()
    {
        Assert.Equal(48, DashboardLayoutMetrics.GetTodayActionMinHeight(TextScale.ExtraSmall));
        Assert.Equal(48, DashboardLayoutMetrics.GetTodayActionMinHeight(TextScale.Small));
        Assert.Equal(52, DashboardLayoutMetrics.GetTodayActionMinHeight(TextScale.Normal));
        Assert.Equal(56, DashboardLayoutMetrics.GetTodayActionMinHeight(TextScale.Large));
        Assert.Equal(56, DashboardLayoutMetrics.GetTodayActionMinHeight(TextScale.ExtraLarge));
        Assert.All(AllScales, scale => Assert.True(DashboardLayoutMetrics.GetTodayActionMinHeight(scale) >= DashboardLayoutMetrics.MinimumTouchTarget));
    }

    [Fact]
    public void TaskBar_IsLowerInTheSmallTiersAndNeverBelow56Dp()
    {
        Assert.Equal(56, DashboardLayoutMetrics.GetTaskBarMinHeight(TextScale.ExtraSmall));
        Assert.Equal(56, DashboardLayoutMetrics.GetTaskBarMinHeight(TextScale.Small));
        Assert.Equal(64, DashboardLayoutMetrics.GetTaskBarMinHeight(TextScale.Normal));
        Assert.Equal(72, DashboardLayoutMetrics.GetTaskBarMinHeight(TextScale.Large));
        Assert.All(AllScales, scale => Assert.True(DashboardLayoutMetrics.GetTaskBarMinHeight(scale) >= 56));
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, false)]
    [InlineData(TextScale.Small, false)]
    [InlineData(TextScale.Normal, false)]
    [InlineData(TextScale.Large, true)]
    [InlineData(TextScale.ExtraLarge, true)]
    public void TodayActions_StandBeneathEachOtherFromLargeOn(TextScale scale, bool expected)
    {
        Assert.Equal(expected, DashboardLayoutMetrics.StacksTodayActions(scale));
        Assert.Equal(expected, DashboardAppearance.Resolve(new AppSettings { TextScale = scale }, new()).StacksTodayActions);
    }

    [Fact]
    public void TodayButtons_NeverBreakTheirTextInsideAWord()
    {
        var buttons = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls/TodayPanelView.xaml"))
            .Descendants().Where(e => e.Name.LocalName == "Button").ToList();

        Assert.Equal(2, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("NoWrap", (string?)b.Attribute("LineBreakMode")));
        Assert.All(buttons, b => Assert.Equal("{DynamicResource TodayActionMinHeight}", (string?)b.Attribute("MinimumHeightRequest")));
    }

    [Fact]
    public void Elephant_KeepsOneSizeUpToNormalAndGrowsFromLargeOn()
    {
        var small = DashboardLayoutMetrics.GetMascotHeight(TextScale.ExtraSmall);

        Assert.Equal(small, DashboardLayoutMetrics.GetMascotHeight(TextScale.Small));
        Assert.Equal(small, DashboardLayoutMetrics.GetMascotHeight(TextScale.Normal));
        Assert.True(small > 108);
        Assert.True(DashboardLayoutMetrics.GetMascotHeight(TextScale.Large) > small * 1.1);
        Assert.True(DashboardLayoutMetrics.GetMascotHeight(TextScale.ExtraLarge) > DashboardLayoutMetrics.GetMascotHeight(TextScale.Large));
    }

    [Theory]
    [InlineData(1, "1 Aufgabe")]
    [InlineData(2, "2 Aufgaben")]
    [InlineData(5, "5 Aufgaben")]
    public void ShortText_UsesTheSingularOnlyForExactlyOneTask(int open, string expected)
    {
        Assert.Equal(expected, DashboardTaskBarViewModel.FormatShort(open));
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, false)]
    [InlineData(TextScale.Small, false)]
    [InlineData(TextScale.Normal, false)]
    [InlineData(TextScale.Large, true)]
    [InlineData(TextScale.ExtraLarge, true)]
    public void ShortText_IsUsedFromLargeOn(TextScale scale, bool expected)
    {
        Assert.Equal(expected, DashboardTaskBarViewModel.UsesShortText(scale));
    }

    [Theory]
    [InlineData("#1D5BBF", "#FFFFFF", false)]
    [InlineData("#8DB6F5", "#0B1626", false)]
    [InlineData("#0A3677", "#FFFFFF", true)]
    [InlineData("#A9CBFF", "#000000", true)]
    public void ProgressColor_IsLighterThanTheAccentAndKeepsTheTextReadable(string primary, string onPrimary, bool highContrast)
    {
        var accent = RgbColor.Parse(primary);
        var text = RgbColor.Parse(onPrimary);

        var fill = TaskBarProgressColor.Derive(accent, text, highContrast);

        Assert.True(ColorContrastHelper.RelativeLuminance(fill) > ColorContrastHelper.RelativeLuminance(accent));
        var minimum = highContrast ? ColorContrastHelper.Enhanced : ColorContrastHelper.NormalText;
        Assert.True(ColorContrastHelper.ContrastRatio(text, fill) >= Math.Min(minimum, ColorContrastHelper.ContrastRatio(text, accent)));
    }

    [Fact]
    public void ContentBeneathTheTaskBar_UsesAFixedPaddingOf16()
    {
        // Martin's UI commit b83245f replaced the scalable DashboardContentPadding with a fixed padding of 16.
        var content = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views/MainPage.xaml")).Descendants()
            .Single(e => e.Name.LocalName == "VerticalStackLayout" && (string?)e.Attribute("Style") == "{StaticResource PageLayout}");
        var spacing = ThemeSizeResources.Spacing();

        Assert.Equal("16", (string?)content.Attribute("Padding"));
        Assert.Equal("TaskBar", (string?)content.ElementsBeforeSelf().Last().Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")));
        Assert.True(spacing["DashboardSectionDividerMargin"][1] < 16);
    }
}
