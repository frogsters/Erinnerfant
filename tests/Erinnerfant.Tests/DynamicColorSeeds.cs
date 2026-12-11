using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Synthetic Material You seeds for palette tests.</summary>
internal static class DynamicColorSeeds
{
    /// <summary>Tonal palette from white (shade 0) over <paramref name="mid"/> (shade 500) to black (shade 1000).</summary>
    public static TonalPalette Ramp(string mid)
    {
        var color = RgbColor.Parse(mid);
        return new TonalPalette(TonalPalette.Shades.ToDictionary(
            shade => shade,
            shade => shade <= 500
                ? RgbColor.White.Blend(color, shade / 500.0)
                : color.Blend(RgbColor.Black, (shade - 500) / 500.0)));
    }

    /// <summary>Tonal palette with the same color for every shade.</summary>
    public static TonalPalette Flat(string hex) =>
        new(TonalPalette.Shades.ToDictionary(shade => shade, _ => RgbColor.Parse(hex)));

    /// <summary>A typical wallpaper seed: green accent and slightly tinted neutrals.</summary>
    public static DynamicColorSeed Green { get; } = new(Ramp("#3A8F4C"), Ramp("#6B8A70"), Ramp("#777A76"), Ramp("#727970"));

    /// <summary>A pale wallpaper whose accent is far too light for text on white.</summary>
    public static DynamicColorSeed PaleYellow { get; } = new(Flat("#F3E7A1"), Flat("#EFE6C4"), Ramp("#8C8A80"), Ramp("#8F8B7C"));

    /// <summary>A broken token set whose light page background is black while surfaces stay white.</summary>
    public static DynamicColorSeed Broken { get; } = new(
        Ramp("#3A8F4C"),
        Ramp("#6B8A70"),
        new TonalPalette(TonalPalette.Shades.ToDictionary(shade => shade, shade => shade == 50 ? RgbColor.Black : RgbColor.White)),
        Ramp("#727970"));
}
