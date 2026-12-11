namespace Erinnerfant.Services.Theming.Maui;

/// <summary>
/// Converts between palette <see cref="ResourceDictionary"/> instances and <see cref="ThemePalette"/>.
/// </summary>
public static class PaletteResources
{
    /// <summary>Reads all palette colors from <paramref name="dictionary"/>.</summary>
    /// <exception cref="KeyNotFoundException">A palette key is missing or not a color.</exception>
    public static ThemePalette Read(ResourceDictionary dictionary)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        return ThemePalette.FromLookup(key => dictionary.TryGetValue(key, out var value) && value is Color color
            ? RgbColor.FromUnit(color.Red, color.Green, color.Blue)
            : throw new KeyNotFoundException($"Palette color '{key}' is missing."));
    }

    /// <summary>Writes all colors and their brush variants of <paramref name="palette"/> into <paramref name="dictionary"/>.</summary>
    public static void Write(ResourceDictionary dictionary, ThemePalette palette)
    {
        ArgumentNullException.ThrowIfNull(dictionary);
        ArgumentNullException.ThrowIfNull(palette);

        foreach (var key in ThemePalette.Keys)
        {
            dictionary[key] = ToColor(palette[key]);
        }

        foreach (var (brush, color) in ThemeColorKeys.Brushes)
        {
            dictionary[brush] = new SolidColorBrush(ToColor(palette[color]));
        }
    }

    /// <summary>Converts a framework-independent color into a MAUI color.</summary>
    internal static Color ToColor(RgbColor color) => Color.FromRgb(color.R, color.G, color.B);
}
