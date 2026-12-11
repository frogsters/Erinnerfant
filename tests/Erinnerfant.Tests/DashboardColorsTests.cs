using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Verifies the fixed start page colors of issue #29 against the palettes they are combined with.</summary>
public class DashboardColorsTests
{
    public static TheoryData<PaletteKind, string, bool> Palettes => new()
    {
        { PaletteKind.LightNormal, "LightNormal", false },
        { PaletteKind.DarkNormal, "DarkNormal", false },
        { PaletteKind.LightHigh, "LightHigh", true },
        { PaletteKind.DarkHigh, "DarkHigh", true }
    };

    [Theory]
    [InlineData(PaletteKind.LightNormal, "#1D5BBF")]
    [InlineData(PaletteKind.DarkNormal, "#164A9E")]
    [InlineData(PaletteKind.LightHigh, "#0A2A66")]
    [InlineData(PaletteKind.DarkHigh, "#0A2A66")]
    public void Header_UsesTheAppColorOfThePalette(PaletteKind palette, string expected)
    {
        Assert.Equal(RgbColor.Parse(expected), DashboardColors.For(palette).Header);
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void HeaderTexts_AreReadable(PaletteKind palette, string _, bool highContrast)
    {
        var colors = DashboardColors.For(palette);
        var minimum = PaletteContrastRules.TextMinimum(highContrast);

        Assert.True(ColorContrastHelper.MeetsContrast(colors.OnHeader, colors.Header, minimum));
        Assert.True(ColorContrastHelper.MeetsContrast(colors.OnHeaderSecondary, colors.Header, minimum));
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void CompactHelpText_IsRedAndReadableOnEveryBackground(PaletteKind palette, string name, bool highContrast)
    {
        var colors = DashboardColors.For(palette);
        var page = PaletteXaml.LoadPalette(name).PageBackground;
        var minimum = PaletteContrastRules.TextMinimum(highContrast);

        Assert.True(colors.HelpCompactText.R > 1.5 * Math.Max(colors.HelpCompactText.G, colors.HelpCompactText.B), "The compact help text must be red.");
        Assert.True(ColorContrastHelper.MeetsContrast(colors.HelpCompactText, colors.FlatBackground, minimum));
        Assert.True(ColorContrastHelper.MeetsContrast(colors.HelpCompactText, page, minimum));
        Assert.All(colors.GetAmbientBackgrounds(), background =>
            Assert.True(ColorContrastHelper.MeetsContrast(colors.HelpCompactText, background, minimum)));
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void PageTexts_StayReadableOnTheAmbientAndTheFlatBackground(PaletteKind palette, string name, bool highContrast)
    {
        var colors = DashboardColors.For(palette);
        var texts = PaletteXaml.LoadPalette(name);
        var minimum = PaletteContrastRules.TextMinimum(highContrast);

        foreach (var background in colors.GetAmbientBackgrounds().Append(colors.FlatBackground))
        {
            Assert.True(ColorContrastHelper.MeetsContrast(texts.TextPrimary, background, minimum), $"{name}: primary text on {background}");
            Assert.True(ColorContrastHelper.MeetsContrast(texts.TextSecondary, background, minimum), $"{name}: secondary text on {background}");
        }
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal, "#F6F7F9")]
    [InlineData(PaletteKind.DarkNormal, "#12161F")]
    [InlineData(PaletteKind.DarkHigh, "#000000")]
    public void FlatBackground_MatchesTheDesign(PaletteKind palette, string expected)
    {
        Assert.Equal(RgbColor.Parse(expected), DashboardColors.For(palette).FlatBackground);
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal)]
    [InlineData(PaletteKind.DarkNormal)]
    public void AmbientBackground_IsASubtleGradientWithBarelyVisibleWaves(PaletteKind palette)
    {
        var colors = DashboardColors.For(palette);

        Assert.NotEqual(colors.AmbientTop, colors.AmbientBottom);
        Assert.InRange(colors.WaveOpacity, 0.05, 0.2);
        Assert.Equal(ThemeResolver.IsDark(palette), colors.AmbientMiddle.R < 128);
    }

    [Fact]
    public void Resources_CoverEveryColorKey()
    {
        var keys = typeof(DashboardColorKeys).GetFields()
            .Select(f => (string)f.GetValue(null)!)
            .Except([DashboardColorKeys.WaveOpacity, DashboardColorKeys.HeaderBrush]);

        Assert.Equal(keys.Order(), DashboardColors.For(PaletteKind.LightNormal).ToResources().Keys.Order());
    }

    [Theory]
    [InlineData(PaletteKind.LightNormal)]
    [InlineData(PaletteKind.DarkNormal)]
    public void HeaderTexts_StayReadableOnTheSkyOfTheElephant(PaletteKind palette)
    {
        var colors = DashboardColors.For(palette);
        var minimum = PaletteContrastRules.TextMinimum(highContrast: false);

        foreach (var sky in new[] { colors.SkyTop, colors.SkyBottom })
        {
            Assert.True(ColorContrastHelper.MeetsContrast(colors.OnHeader, sky, minimum));
            Assert.True(ColorContrastHelper.MeetsContrast(colors.OnHeaderSecondary, sky, minimum));
        }
    }

    [Fact]
    public void Landscapes_FollowTheTheme()
    {
        var light = DashboardColors.For(PaletteKind.LightNormal);
        var dark = DashboardColors.For(PaletteKind.DarkNormal);

        Assert.True(ColorContrastHelper.RelativeLuminance(dark.Meadow) < ColorContrastHelper.RelativeLuminance(light.Meadow));
        Assert.True(ColorContrastHelper.RelativeLuminance(dark.Desert) < ColorContrastHelper.RelativeLuminance(light.Desert));
        Assert.True(ColorContrastHelper.RelativeLuminance(dark.SkyTop) < ColorContrastHelper.RelativeLuminance(light.SkyTop));
    }
}
