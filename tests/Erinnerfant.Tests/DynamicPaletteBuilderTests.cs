using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

public class DynamicPaletteBuilderTests
{
    public static TheoryData<string, bool> Variants => new()
    {
        { "LightNormal", false },
        { "DarkNormal", true }
    };

    [Theory]
    [MemberData(nameof(Variants))]
    public void TryBuild_DerivesAccessibleColorsFromTheWallpaper(string basePalette, bool dark)
    {
        var palette = PaletteXaml.LoadPalette(basePalette);

        Assert.True(DynamicPaletteBuilder.TryBuild(palette, DynamicColorSeeds.Green, dark, out var dynamic));

        Assert.Empty(PaletteContrastRules.FindViolations(dynamic, highContrast: false));
        Assert.NotEqual(palette.Primary, dynamic.Primary);
        Assert.True(dynamic.Primary.G > dynamic.Primary.B, "The primary color should follow the green wallpaper.");
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void TryBuild_KeepsErrorAndDisabledColorsOfTheBasePalette(string basePalette, bool dark)
    {
        var palette = PaletteXaml.LoadPalette(basePalette);

        Assert.True(DynamicPaletteBuilder.TryBuild(palette, DynamicColorSeeds.Green, dark, out var dynamic));

        Assert.Equal(palette.DisabledBackground, dynamic.DisabledBackground);
        Assert.Equal(palette.DisabledText, dynamic.DisabledText);
    }

    [Theory]
    [MemberData(nameof(Variants))]
    public void TryBuild_RaisesLowContrastWallpaperColors(string basePalette, bool dark)
    {
        var palette = PaletteXaml.LoadPalette(basePalette);

        Assert.True(DynamicPaletteBuilder.TryBuild(palette, DynamicColorSeeds.PaleYellow, dark, out var dynamic));

        Assert.Empty(PaletteContrastRules.FindViolations(dynamic, highContrast: false));
        Assert.True(ColorContrastHelper.ContrastRatio(dynamic.OnPrimary, dynamic.Primary) >= ColorContrastHelper.NormalText);
        Assert.True(ColorContrastHelper.ContrastRatio(dynamic.Primary, dynamic.Surface) >= ColorContrastHelper.NormalText);
    }

    [Theory]
    [InlineData("#C0392B", false)]
    [InlineData("#E67E22", false)]
    [InlineData("#F1C40F", true)]
    [InlineData("#16A085", true)]
    [InlineData("#2980B9", false)]
    [InlineData("#8E44AD", true)]
    [InlineData("#D35490", false)]
    public void TryBuild_SucceedsForTypicalWallpaperHues(string accent, bool dark)
    {
        var seed = new DynamicColorSeed(
            DynamicColorSeeds.Ramp(accent), DynamicColorSeeds.Ramp(accent), DynamicColorSeeds.Ramp("#7A7A7A"), DynamicColorSeeds.Ramp("#787C80"));
        var palette = PaletteXaml.LoadPalette(dark ? "DarkNormal" : "LightNormal");

        Assert.True(DynamicPaletteBuilder.TryBuild(palette, seed, dark, out var dynamic));
        Assert.Empty(PaletteContrastRules.FindViolations(dynamic, highContrast: false));
    }

    [Fact]
    public void TryBuild_FailsSafelyWhenNoAccessiblePaletteExists()
    {
        var palette = PaletteXaml.LoadPalette("LightNormal");

        Assert.False(DynamicPaletteBuilder.TryBuild(palette, DynamicColorSeeds.Broken, dark: false, out var dynamic));
        Assert.Null(dynamic);
    }

    [Fact]
    public void TryBuild_IsDeterministic()
    {
        var palette = PaletteXaml.LoadPalette("DarkNormal");

        DynamicPaletteBuilder.TryBuild(palette, DynamicColorSeeds.PaleYellow, dark: true, out var first);
        DynamicPaletteBuilder.TryBuild(palette, DynamicColorSeeds.PaleYellow, dark: true, out var second);

        Assert.Equal(first, second);
    }

    [Fact]
    public void EnforceContrast_LeavesAccessiblePalettesUnchanged()
    {
        var palette = PaletteXaml.LoadPalette("LightNormal");

        Assert.Equal(palette, DynamicPaletteBuilder.EnforceContrast(palette));
    }

    [Fact]
    public void UnsupportedProvider_ReportsNoDynamicColors()
    {
        var provider = new UnsupportedDynamicColorProvider();

        Assert.False(provider.IsSupported);
        Assert.False(provider.TryGetSeed(out var seed));
        Assert.Null(seed);
    }

    [Fact]
    public void TonalPalette_RequiresEveryShade()
    {
        var incomplete = TonalPalette.Shades.Where(s => s != 500).ToDictionary(s => s, _ => RgbColor.White);

        Assert.Throws<ArgumentException>(() => new TonalPalette(incomplete));
    }

    [Fact]
    public void TonalPalette_ComparesByValue()
    {
        Assert.Equal(DynamicColorSeeds.Ramp("#3A8F4C"), DynamicColorSeeds.Ramp("#3A8F4C"));
        Assert.NotEqual(DynamicColorSeeds.Ramp("#3A8F4C"), DynamicColorSeeds.Ramp("#3A8F4D"));
        Assert.Equal(DynamicColorSeeds.Green, new DynamicColorSeed(
            DynamicColorSeeds.Ramp("#3A8F4C"), DynamicColorSeeds.Ramp("#6B8A70"), DynamicColorSeeds.Ramp("#777A76"), DynamicColorSeeds.Ramp("#727970")));
    }

    [Fact]
    public void TonalPalette_RejectsUnknownShades()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DynamicColorSeeds.Ramp("#3A8F4C")[550]);
    }
}
