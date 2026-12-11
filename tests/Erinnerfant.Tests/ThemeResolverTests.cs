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

    [Fact]
    public void DefaultSettings_AreSystemNormalNormal()
    {
        var settings = new AppSettings();

        Assert.Equal(ThemeMode.System, settings.Theme);
        Assert.Equal(ContrastMode.Normal, settings.Contrast);
        Assert.Equal(TextScale.Normal, settings.TextScale);
        Assert.True(settings.UseDynamicColors);
    }

    [Theory]
    [InlineData(TextScale.Small, 0.85)]
    [InlineData(TextScale.Normal, 1.0)]
    [InlineData(TextScale.Large, 1.2)]
    [InlineData(TextScale.ExtraLarge, 1.4)]
    public void GetFontScale_GrowsWithSetting(TextScale scale, double expected)
    {
        Assert.Equal(expected, ThemeResolver.GetFontScale(scale));
    }

    [Fact]
    public void GetFontScale_OrdersOptionsFromSmallToExtraLarge()
    {
        var scales = new[] { TextScale.Small, TextScale.Normal, TextScale.Large, TextScale.ExtraLarge }
            .Select(ThemeResolver.GetFontScale)
            .ToArray();

        Assert.Equal(scales.Order(), scales);
        Assert.Equal(scales.Length, scales.Distinct().Count());
    }

    [Fact]
    public void Small_KeepsEveryBaseFontSizeLegible()
    {
        const double minimumLegibleSize = 16;
        var path = Path.Combine(AppContext.BaseDirectory, "Themes", "Sizes.xaml");
        var sizes = XDocument.Load(path).Root!.Elements()
            .Select(e => double.Parse(e.Value, CultureInfo.InvariantCulture))
            .ToArray();

        Assert.NotEmpty(sizes);
        Assert.All(sizes, size => Assert.True(
            Math.Round(size * ThemeResolver.GetFontScale(TextScale.Small)) >= minimumLegibleSize,
            $"Base size {size} drops below {minimumLegibleSize} at text size Small."));
    }
}
