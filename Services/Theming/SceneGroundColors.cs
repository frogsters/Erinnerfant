using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// The colors of the task entries and the task bar that follow the elephant landscape (issue #87): the ground is the
/// bottom-most color of the scene, the front hill of the meadow or the front dune of the desert, taken from the start page
/// colors. Text, secondary text and the progress fill are derived from existing palette colors so they stay readable.
/// </summary>
/// <param name="Ground">Bottom-most color of the landscape.</param>
/// <param name="OnGround">Title, icons and task bar text on <paramref name="Ground"/>.</param>
/// <param name="OnGroundSecondary">Secondary text on <paramref name="Ground"/>.</param>
/// <param name="Progress">Fill of the task bar progress, distinguishable from <paramref name="Ground"/>.</param>
/// <param name="Divider">Faint line between task entries, derived like the section lines of issue #81.</param>
public sealed record SceneGroundColors(
    RgbColor Ground,
    RgbColor OnGround,
    RgbColor OnGroundSecondary,
    RgbColor Progress,
    RgbColor Divider)
{
    /// <summary>Smallest contrast between the progress fill and the ground that still reads as a fill.</summary>
    public const double MinimumFillContrast = 1.3;

    private const double Step = 0.01;
    private const double MaxBlend = 0.6;

    /// <summary>Gets the colors for <paramref name="scene"/> in <paramref name="palette"/>.</summary>
    /// <param name="scene">The landscape shown behind the elephant.</param>
    /// <param name="palette">The active palette.</param>
    /// <param name="colors">The palette colors, possibly with Material You accents.</param>
    /// <param name="highContrast">Whether the high contrast rules apply.</param>
    public static SceneGroundColors For(TamagotchiScene scene, PaletteKind palette, ThemePalette colors, bool highContrast)
    {
        ArgumentNullException.ThrowIfNull(colors);

        var landscape = DashboardColors.For(palette);
        var isDesert = scene == TamagotchiScene.Desert;
        var ground = isDesert ? landscape.Desert : landscape.Meadow;
        var shade = isDesert ? landscape.DesertShade : landscape.MeadowShade;
        var minimumText = highContrast ? ColorContrastHelper.Enhanced : ColorContrastHelper.NormalText;

        var onGround = ChooseOnGround(ground, colors, minimumText);
        var onGroundSecondary = ColorContrastHelper.MeetsContrast(colors.TextSecondary, ground, minimumText)
            ? colors.TextSecondary
            : onGround;
        var progress = DeriveProgress(ground, shade, onGround, minimumText);

        return new SceneGroundColors(
            ground,
            onGround,
            onGroundSecondary,
            progress,
            SectionDividerColor.Derive(ground, onGround, highContrast));
    }

    /// <summary>
    /// Keeps the normal text color where it is readable on the ground; otherwise takes the first of the text on the accent,
    /// black and white that reaches <paramref name="minimum"/>, or the one with the highest contrast.
    /// </summary>
    private static RgbColor ChooseOnGround(RgbColor ground, ThemePalette colors, double minimum)
    {
        RgbColor[] candidates = [colors.TextPrimary, colors.OnPrimary, RgbColor.Black, RgbColor.White];
        foreach (var candidate in candidates)
        {
            if (ColorContrastHelper.MeetsContrast(candidate, ground, minimum))
            {
                return candidate;
            }
        }

        return candidates.MaxBy(candidate => ColorContrastHelper.ContrastRatio(candidate, ground));
    }

    /// <summary>
    /// Uses the back hill or dune of the same landscape when it differs enough from the ground and keeps the text readable;
    /// otherwise mixes the ground towards white or black in small steps until the fill differs enough.
    /// </summary>
    private static RgbColor DeriveProgress(RgbColor ground, RgbColor shade, RgbColor onGround, double minimumText)
    {
        if (shade != ground
            && ColorContrastHelper.ContrastRatio(shade, ground) >= MinimumFillContrast - 0.1
            && ColorContrastHelper.MeetsContrast(onGround, shade, minimumText))
        {
            return shade;
        }

        RgbColor? best = null;
        foreach (var target in new[] { RgbColor.White, RgbColor.Black })
        {
            for (var amount = Step; amount <= MaxBlend + 1e-9; amount += Step)
            {
                var candidate = ground.Blend(target, amount);
                if (ColorContrastHelper.ContrastRatio(candidate, ground) >= MinimumFillContrast
                    && ColorContrastHelper.MeetsContrast(onGround, candidate, minimumText))
                {
                    return candidate;
                }
            }
        }

        // No blend keeps the full text contrast: take the most distinct blend on which the text still reaches 3:1.
        foreach (var target in new[] { RgbColor.White, RgbColor.Black })
        {
            for (var amount = Step; amount <= MaxBlend + 1e-9; amount += Step)
            {
                var candidate = ground.Blend(target, amount);
                if (ColorContrastHelper.MeetsContrast(onGround, candidate, ColorContrastHelper.LargeUi)
                    && (best is null || ColorContrastHelper.ContrastRatio(candidate, ground) > ColorContrastHelper.ContrastRatio(best.Value, ground)))
                {
                    best = candidate;
                }
            }
        }

        return best ?? ground;
    }
}
