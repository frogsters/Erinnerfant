using System.Globalization;
using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

public class ThemeResolverTests
{
    [Theory]
    [InlineData(ThemeMode.Light, ContrastMode.Normal, true, PaletteKind.LightNormal)]
    [InlineData(ThemeMode.Light, ContrastMode.High, true, PaletteKind.LightHigh)]
    [InlineData(ThemeMode.Dark, ContrastMode.Normal, false, PaletteKind.DarkNormal)]
    [InlineData(ThemeMode.Dark, ContrastMode.High, false, PaletteKind.DarkHigh)]
    [InlineData(ThemeMode.System, ContrastMode.Normal, true, PaletteKind.DarkNormal)]
    [InlineData(ThemeMode.System, ContrastMode.High, false, PaletteKind.LightHigh)]
    public void ResolvePalette_CombinesThemeContrastAndSystem(
        ThemeMode theme,
        ContrastMode contrast,
        bool systemIsDark,
        PaletteKind expected)
    {
        var settings = new AppSettings(theme, contrast);

        Assert.Equal(expected, ThemeResolver.ResolvePalette(settings, systemIsDark));
    }

    [Theory]
    [InlineData(ContrastMode.System, true, false, PaletteKind.LightHigh)]
    [InlineData(ContrastMode.System, false, false, PaletteKind.LightNormal)]
    [InlineData(ContrastMode.System, true, true, PaletteKind.DarkHigh)]
    [InlineData(ContrastMode.Normal, true, true, PaletteKind.DarkNormal)]
    [InlineData(ContrastMode.High, false, false, PaletteKind.LightHigh)]
    public void ResolvePalette_FollowsSystemContrastUnlessChosenExplicitly(
        ContrastMode contrast,
        bool systemHighContrast,
        bool systemIsDark,
        PaletteKind expected)
    {
        var settings = new AppSettings(ThemeMode.System, contrast);

        Assert.Equal(expected, ThemeResolver.ResolvePalette(settings, systemIsDark, systemHighContrast));
    }

    [Theory]
    [InlineData(ContrastMode.Normal, 0)]
    [InlineData(ContrastMode.High, 1)]
    [InlineData(ContrastMode.System, 2)]
    public void ContrastMode_KeepsStableNumericValues(ContrastMode contrast, int expected)
    {
        Assert.Equal(expected, (int)contrast);
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal, true, true, true)]
    [InlineData(PaletteKind.DarkNormal, true, true, true)]
    [InlineData(PaletteKind.LightHigh, true, true, false)]
    [InlineData(PaletteKind.DarkHigh, true, true, false)]
    [InlineData(PaletteKind.LightNormal, false, true, false)]
    [InlineData(PaletteKind.DarkNormal, true, false, false)]
    public void ShouldUseDynamicColors_NeverTintsHighContrastOrUnsupportedDevices(
        PaletteKind palette,
        bool useDynamicColors,
        bool supported,
        bool expected)
    {
        var settings = new AppSettings(UseDynamicColors: useDynamicColors);

        Assert.Equal(expected, ThemeResolver.ShouldUseDynamicColors(settings, palette, supported));
    }

    [Fact]
    public void ShouldUseDynamicColors_FollowsTheSystemContrastPreference()
    {
        var settings = new AppSettings(Contrast: ContrastMode.System);

        var palette = ThemeResolver.ResolvePalette(settings, systemIsDark: false, systemHighContrast: true);

        Assert.False(ThemeResolver.ShouldUseDynamicColors(settings, palette, dynamicColorsSupported: true));
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal, false)]
    [InlineData(PaletteKind.LightHigh, false)]
    [InlineData(PaletteKind.DarkNormal, true)]
    [InlineData(PaletteKind.DarkHigh, true)]
    public void IsDark_MatchesThePalette(PaletteKind palette, bool expected)
    {
        Assert.Equal(expected, ThemeResolver.IsDark(palette));
    }

    [Theory]
    [InlineData(TextScale.Normal, 1.0, 1.0)]
    [InlineData(TextScale.ExtraLarge, 1.0, 1.4)]
    [InlineData(TextScale.ExtraLarge, 1.3, 1.4)]
    [InlineData(TextScale.ExtraLarge, 1.5, 1.3333)]
    [InlineData(TextScale.ExtraLarge, 2.0, 1.0)]
    [InlineData(TextScale.Large, 2.0, 1.0)]
    [InlineData(TextScale.Small, 2.0, 0.85)]
    [InlineData(TextScale.Small, 0.85, 0.85)]
    [InlineData(TextScale.ExtraSmall, 1.0, 0.75)]
    [InlineData(TextScale.ExtraSmall, 2.0, 0.75)]
    [InlineData(TextScale.Large, 0.85, 1.2)]
    public void GetEffectiveFontScale_RespectsTheSystemFontScale(TextScale scale, double systemFontScale, double expected)
    {
        Assert.Equal(expected, ThemeResolver.GetEffectiveFontScale(scale, systemFontScale), precision: 4);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall)]
    [InlineData(TextScale.Small)]
    [InlineData(TextScale.Normal)]
    [InlineData(TextScale.Large)]
    [InlineData(TextScale.ExtraLarge)]
    public void GetEffectiveFontScale_NeverExceedsTheCombinedMaximumForEnlargingChoices(TextScale scale)
    {
        foreach (var system in new[] { 1.0, 1.15, 1.3, 1.5, 1.8, 2.0 })
        {
            var combined = ThemeResolver.GetEffectiveFontScale(scale, system) * system;
            Assert.True(
                combined <= Math.Max(ThemeResolver.MaxCombinedFontScale, system) + 1e-9,
                $"{scale} at system scale {system} gives {combined:F2}.");
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    public void GetEffectiveFontScale_IgnoresInvalidSystemScales(double systemFontScale)
    {
        Assert.Equal(1.4, ThemeResolver.GetEffectiveFontScale(TextScale.ExtraLarge, systemFontScale));
    }

    [Fact]
    public void DefaultSettings_FollowTheSystemThemeAndContrast()
    {
        var settings = new AppSettings();

        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Equal(ContrastMode.System, settings.Contrast);
        Assert.Equal(TextScale.Normal, settings.TextScale);
        Assert.True(settings.UseDynamicColors);
    }

    [Theory]
    [InlineData(TextScale.ExtraSmall, 0.75)]
    [InlineData(TextScale.Small, 0.85)]
    [InlineData(TextScale.Normal, 1.0)]
    [InlineData(TextScale.Large, 1.2)]
    [InlineData(TextScale.ExtraLarge, 1.4)]
    public void GetFontScale_GrowsWithSetting(TextScale scale, double expected)
    {
        Assert.Equal(expected, ThemeResolver.GetFontScale(scale));
    }

    [Fact]
    public void GetFontScale_OrdersOptionsFromExtraSmallToExtraLarge()
    {
        var scales = new[] { TextScale.ExtraSmall, TextScale.Small, TextScale.Normal, TextScale.Large, TextScale.ExtraLarge }
            .Select(ThemeResolver.GetFontScale)
            .ToArray();

        Assert.Equal(scales.Order(), scales);
        Assert.Equal(scales.Length, scales.Distinct().Count());
    }

    [Theory]
    [InlineData(TextScale.Small, 16)]
    [InlineData(TextScale.ExtraSmall, 14)]
    public void SmallTiers_KeepEveryBaseFontSizeLegible(TextScale scale, double minimumLegibleSize)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Themes", "Sizes.xaml");
        var sizes = XDocument.Load(path).Root!.Elements()
            .Select(e => double.Parse(e.Value, CultureInfo.InvariantCulture))
            .ToArray();

        Assert.NotEmpty(sizes);
        Assert.All(sizes, size => Assert.True(
            Math.Round(size * ThemeResolver.GetFontScale(scale)) >= minimumLegibleSize,
            $"Base size {size} drops below {minimumLegibleSize} at text size {scale}."));
    }
}
