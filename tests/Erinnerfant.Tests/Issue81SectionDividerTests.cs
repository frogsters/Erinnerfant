using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Guards the faint section line of the start page and the color derived from the page background (issue #81).</summary>
public sealed class Issue81SectionDividerTests
{
    private static RgbColor Background(PaletteKind palette) => DashboardColors.For(palette).FlatBackground;

    private static RgbColor Text(PaletteKind palette) => palette switch
    {
        PaletteKind.LightNormal => RgbColor.Parse("#1A1F26"),
        PaletteKind.DarkNormal => RgbColor.Parse("#EEF1F5"),
        PaletteKind.LightHigh => RgbColor.Black,
        _ => RgbColor.White
    };

    private static double Luminance(RgbColor color) => ColorContrastHelper.RelativeLuminance(color);

    [Theory]
    [InlineData(PaletteKind.LightNormal)]
    [InlineData(PaletteKind.LightHigh)]
    public void LightThemes_GetALineSlightlyDarkerThanTheBackground(PaletteKind palette)
    {
        var line = SectionDividerColor.Derive(Background(palette), Text(palette), palette == PaletteKind.LightHigh);

        Assert.True(Luminance(line) < Luminance(Background(palette)));
    }

    [Theory]
    [InlineData(PaletteKind.DarkNormal)]
    [InlineData(PaletteKind.DarkHigh)]
    public void DarkThemes_GetALineSlightlyLighterThanTheBackground(PaletteKind palette)
    {
        var line = SectionDividerColor.Derive(Background(palette), Text(palette), palette == PaletteKind.DarkHigh);

        Assert.True(Luminance(line) > Luminance(Background(palette)));
    }

    [Fact]
    public void NormalPalettes_MixSevenPercentOfTheTextColor()
    {
        Assert.Equal("#E7E8EA", SectionDividerColor.Derive(Background(PaletteKind.LightNormal), Text(PaletteKind.LightNormal), false).ToHex());
        Assert.Equal("#21252E", SectionDividerColor.Derive(Background(PaletteKind.DarkNormal), Text(PaletteKind.DarkNormal), false).ToHex());
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal)]
    [InlineData(PaletteKind.DarkNormal)]
    public void NormalPalettes_KeepTheLineCloseToTheBackground(PaletteKind palette)
    {
        var background = Background(palette);
        var line = SectionDividerColor.Derive(background, Text(palette), false);

        Assert.InRange(SectionDividerColor.NormalAmount, 0.06, 0.08);
        Assert.True(ColorContrastHelper.ContrastRatio(line, background) < 1.5);
    }

    [Theory]
    [InlineData(PaletteKind.LightHigh)]
    [InlineData(PaletteKind.DarkHigh)]
    public void HighContrast_MakesTheLineClearerThanInTheNormalPalette(PaletteKind high)
    {
        var normal = high == PaletteKind.LightHigh ? PaletteKind.LightNormal : PaletteKind.DarkNormal;
        var highDistance = Math.Abs(Luminance(SectionDividerColor.Derive(Background(high), Text(high), true)) - Luminance(Background(high)));
        var normalDistance = Math.Abs(Luminance(SectionDividerColor.Derive(Background(normal), Text(normal), false)) - Luminance(Background(normal)));

        Assert.True(SectionDividerColor.HighContrastAmount > SectionDividerColor.NormalAmount);
        Assert.True(highDistance > normalDistance);
    }

    [Fact]
    public void SectionHeader_UsesTheDerivedColorThroughTheSharedStyle()
    {
        var style = XamlStyles.Find("DashboardSectionDivider");
        var color = style.Elements().Single(e => (string?)e.Attribute("Property") == "Color");

        Assert.Equal("{DynamicResource DashboardSectionDividerColor}", (string?)color.Attribute("Value"));
        Assert.Contains("DashboardSectionDivider", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Controls/SectionHeaderView.xaml")), StringComparison.Ordinal);
    }
}
