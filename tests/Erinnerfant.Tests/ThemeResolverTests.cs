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

    [Fact]
    public void DefaultSettings_AreSystemNormalNormal()
    {
        var settings = new AppSettings();

        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Equal(ContrastMode.Normal, settings.Contrast);
        Assert.Equal(TextScale.Normal, settings.TextScale);
    }

    [Theory]
    [InlineData(TextScale.Normal, 1.0)]
    [InlineData(TextScale.Large, 1.2)]
    [InlineData(TextScale.ExtraLarge, 1.4)]
    public void GetFontScale_GrowsWithSetting(TextScale scale, double expected)
    {
        Assert.Equal(expected, ThemeResolver.GetFontScale(scale));
    }
}
