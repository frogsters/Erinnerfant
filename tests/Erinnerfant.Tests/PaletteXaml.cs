using System.Xml.Linq;
using Erinnerfant.Services.Theming;

namespace Erinnerfant.Tests;

/// <summary>Reads the palette XAML files copied next to the test assembly.</summary>
internal static class PaletteXaml
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    /// <summary>Gets the raw color values of a palette by key.</summary>
    public static Dictionary<string, string> LoadColors(string palette) =>
        Load(palette).Descendants()
            .Where(e => e.Name.LocalName == "Color")
            .ToDictionary(e => (string)e.Attribute(X + "Key")!, e => e.Value.Trim());

    /// <summary>Gets the brush colors of a palette by brush key.</summary>
    public static Dictionary<string, string> LoadBrushes(string palette) =>
        Load(palette).Descendants()
            .Where(e => e.Name.LocalName == "SolidColorBrush")
            .ToDictionary(e => (string)e.Attribute(X + "Key")!, e => ((string)e.Attribute("Color")!).Trim());

    /// <summary>Gets a palette as <see cref="ThemePalette"/>.</summary>
    public static ThemePalette LoadPalette(string palette)
    {
        var colors = LoadColors(palette);
        return ThemePalette.FromLookup(key => RgbColor.Parse(colors[key]));
    }

    private static XDocument Load(string palette) =>
        XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Themes", $"{palette}.xaml"));
}
