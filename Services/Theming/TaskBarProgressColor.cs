namespace Erinnerfant.Services.Theming;

/// <summary>
/// Derives the lighter fill of the task bar progress from the accent color (issue #80).
/// </summary>
public static class TaskBarProgressColor
{
    /// <summary>Largest share of white mixed into the accent color.</summary>
    public const double MaxLightening = 0.28;

    private const double Step = 0.02;

    /// <summary>
    /// Mixes <paramref name="primary"/> with white as far as possible, but at most <see cref="MaxLightening"/>, while
    /// <paramref name="onPrimary"/> keeps the contrast it needs: 7:1 in the high contrast palettes when the accent
    /// itself reaches it, otherwise 4.5:1.
    /// </summary>
    public static RgbColor Derive(RgbColor primary, RgbColor onPrimary, bool highContrast)
    {
        var baseContrast = ColorContrastHelper.ContrastRatio(onPrimary, primary);
        var minimum = highContrast && baseContrast >= ColorContrastHelper.Enhanced
            ? ColorContrastHelper.Enhanced
            : Math.Min(ColorContrastHelper.NormalText, baseContrast);

        var result = primary;
        for (var amount = Step; amount <= MaxLightening + 1e-9; amount += Step)
        {
            var candidate = primary.Blend(RgbColor.White, amount);
            if (!ColorContrastHelper.MeetsContrast(onPrimary, candidate, minimum))
            {
                break;
            }

            result = candidate;
        }

        return result;
    }
}
