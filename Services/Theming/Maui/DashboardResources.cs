namespace Erinnerfant.Services.Theming.Maui;

/// <summary>Builds the resource dictionary of the start page colors (issue #29).</summary>
public static class DashboardResources
{
    /// <summary>Creates the colors of <paramref name="colors"/> as resources keyed by <see cref="DashboardColorKeys"/>.</summary>
    public static ResourceDictionary Create(DashboardColors colors)
    {
        ArgumentNullException.ThrowIfNull(colors);

        var dictionary = new ResourceDictionary();
        foreach (var (key, color) in colors.ToResources())
        {
            dictionary[key] = PaletteResources.ToColor(color);
        }

        dictionary[DashboardColorKeys.HeaderBrush] = new SolidColorBrush(PaletteResources.ToColor(colors.Header));
        dictionary[DashboardColorKeys.WaveOpacity] = colors.WaveOpacity;
        return dictionary;
    }

    /// <summary>Creates the resources of the diary entry tints (issue #55).</summary>
    public static ResourceDictionary Create(DiaryColors colors)
    {
        ArgumentNullException.ThrowIfNull(colors);

        var dictionary = new ResourceDictionary();
        foreach (var (key, color) in colors.ToResources())
        {
            dictionary[key] = PaletteResources.ToColor(color);
        }

        return dictionary;
    }
}
