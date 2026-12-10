using System.Globalization;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Verifies the WCAG contrast of every palette by reading the XAML files.</summary>
public class PaletteContrastTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    private static readonly string[] RequiredKeys =
    {
        "PageBackground", "Surface", "SurfaceStroke", "InputBackground", "InputStroke", "FocusBackground",
        "TextPrimary", "TextSecondary", "TextPlaceholder", "Primary", "OnPrimary", "PrimaryPressed",
        "SecondaryPressed", "Danger", "DisabledBackground", "DisabledText"
    };

    private static readonly (string Foreground, string Background)[] TextPairs =
    {
        ("TextPrimary", "PageBackground"), ("TextPrimary", "Surface"), ("TextPrimary", "FocusBackground"),
        ("TextSecondary", "PageBackground"), ("TextSecondary", "Surface"),
        ("OnPrimary", "Primary"), ("OnPrimary", "PrimaryPressed"),
        ("Primary", "PageBackground"), ("Primary", "Surface"), ("Primary", "SecondaryPressed"),
        ("TextPlaceholder", "InputBackground"),
        ("Danger", "PageBackground"), ("Danger", "Surface")
    };

    public static TheoryData<string, double> Palettes => new()
    {
        { "LightNormal", 4.5 },
        { "DarkNormal", 4.5 },
        { "LightHigh", 7.0 },
        { "DarkHigh", 7.0 }
    };

    [Theory]
    [MemberData(nameof(Palettes))]
    public void TextPairs_MeetRequiredContrast(string palette, double minimum)
    {
        var colors = Load(palette);

        foreach (var (foreground, background) in TextPairs)
        {
            var ratio = Contrast(colors[foreground], colors[background]);
            Assert.True(ratio >= minimum, $"{palette}: {foreground} on {background} is {ratio:F2}:1, need {minimum}:1");
        }
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void InputStroke_IsVisible(string palette, double minimum)
    {
        var colors = Load(palette);

        // Non-text UI components need 3:1 (WCAG 1.4.11); high contrast palettes use the text level.
        var required = minimum >= 7.0 ? 7.0 : 3.0;
        Assert.True(Contrast(colors["InputStroke"], colors["InputBackground"]) >= required);
        Assert.True(Contrast(colors["InputStroke"], colors["PageBackground"]) >= required);
    }

    [Theory]
    [MemberData(nameof(Palettes))]
    public void Palette_DefinesAllRequiredKeys(string palette, double _)
    {
        var colors = Load(palette);

        foreach (var key in RequiredKeys)
        {
            Assert.True(colors.ContainsKey(key), $"{palette} is missing {key}");
        }
    }

    private static Dictionary<string, string> Load(string palette)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Themes", $"{palette}.xaml");
        return XDocument.Load(path).Descendants()
            .Where(e => e.Name.LocalName == "Color")
            .ToDictionary(e => (string)e.Attribute(X + "Key")!, e => e.Value.Trim());
    }

    private static double Contrast(string first, string second)
    {
        var a = Luminance(first);
        var b = Luminance(second);
        return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
    }

    private static double Luminance(string hex)
    {
        double Channel(int offset)
        {
            var c = int.Parse(hex.AsSpan(1 + offset, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Channel(0)) + (0.7152 * Channel(2)) + (0.0722 * Channel(4));
    }
}
