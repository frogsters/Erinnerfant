using Erinnerfant.Services.Theming;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Colors of the places map (issue #77): confirmed places use the accent color, automatic suggestions its complementary
/// hue, kept dark or light enough to stay visible on the light map tiles. Nothing is hard-coded.
/// </summary>
public static class PlaceMapColors
{
    /// <summary>Minimum contrast of a marker against the light map tiles.</summary>
    public const double MinimumContrast = 3.0;

    private static readonly RgbColor MapBackground = RgbColor.Parse("#F2EFE9");

    /// <summary>Gets the color of a confirmed place: the accent color itself.</summary>
    public static RgbColor ForPlace(RgbColor accent) => accent;

    /// <summary>Gets the color of an automatic suggestion: the accent's hue turned by 180°, darkened until readable.</summary>
    public static RgbColor ForSuggestion(RgbColor accent)
    {
        var (hue, saturation, lightness) = ToHsl(accent);
        var complement = (hue + 180) % 360;

        // A grey accent has no hue to turn: a saturated complement of its lightness still tells the two apart.
        saturation = Math.Max(saturation, 0.55);
        var color = FromHsl(complement, saturation, lightness);
        while (ColorContrastHelper.ContrastRatio(color, MapBackground) < MinimumContrast && lightness > 0.05)
        {
            lightness -= 0.05;
            color = FromHsl(complement, saturation, lightness);
        }

        return color;
    }

    /// <summary>Gets the hue (0–360) of <paramref name="color"/>.</summary>
    public static double HueOf(RgbColor color) => ToHsl(color).Hue;

    private static (double Hue, double Saturation, double Lightness) ToHsl(RgbColor color)
    {
        var r = color.R / 255.0;
        var g = color.G / 255.0;
        var b = color.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var lightness = (max + min) / 2;
        var delta = max - min;
        if (delta < 1e-9)
        {
            return (0, 0, lightness);
        }

        var saturation = delta / (1 - Math.Abs((2 * lightness) - 1));
        double hue;
        if (max == r)
        {
            hue = 60 * (((g - b) / delta) % 6);
        }
        else if (max == g)
        {
            hue = 60 * (((b - r) / delta) + 2);
        }
        else
        {
            hue = 60 * (((r - g) / delta) + 4);
        }

        return ((hue + 360) % 360, saturation, lightness);
    }

    private static RgbColor FromHsl(double hue, double saturation, double lightness)
    {
        var chroma = (1 - Math.Abs((2 * lightness) - 1)) * saturation;
        var x = chroma * (1 - Math.Abs((hue / 60 % 2) - 1));
        var m = lightness - (chroma / 2);
        var (r, g, b) = hue switch
        {
            < 60 => (chroma, x, 0d),
            < 120 => (x, chroma, 0d),
            < 180 => (0d, chroma, x),
            < 240 => (0d, x, chroma),
            < 300 => (x, 0d, chroma),
            _ => (chroma, 0d, x)
        };
        return RgbColor.FromUnit(r + m, g + m, b + m);
    }
}
