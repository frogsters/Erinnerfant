using Erinnerfant.Services.Metrics;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// One distinct curve color per key figure and palette (issue #84), published by the theme service as resources keyed by
/// <see cref="Key"/>. Every color keeps at least 3:1 contrast to the page surface of its palette, so overlaid curves stay
/// readable in light, dark and high contrast.
/// </summary>
public static class MetricColors
{
    private static readonly IReadOnlyDictionary<PaletteKind, string[]> Hex = new Dictionary<PaletteKind, string[]>
    {
        // Order: Calls, Places, Diary, GameMinutes, Activity, CognitiveScore, ProfileStability, DistractionResistance, PersonalBest, PersonalBestAverage.
        [PaletteKind.LightNormal] = ["#1E6FD9", "#2E7D4F", "#9A6700", "#8E44AD", "#C2410C", "#C0392B", "#00838F", "#6D4C41", "#AD1457", "#3949AB"],
        [PaletteKind.LightHigh] = ["#0047AB", "#005A1E", "#6B4400", "#5B1A8C", "#8F2D00", "#8B0000", "#005A60", "#3E2723", "#7A0A3A", "#1A237E"],
        [PaletteKind.DarkNormal] = ["#6FA8FF", "#5FD38D", "#F2C14E", "#C58BF2", "#FF9A57", "#FF7B6E", "#4DD0E1", "#C8A27A", "#F06292", "#9FA8DA"],
        [PaletteKind.DarkHigh] = ["#A8CCFF", "#8CF0B0", "#FFE07A", "#E0B8FF", "#FFC08A", "#FFA59B", "#84FFFF", "#E8CBA8", "#FF9EC4", "#C5CAE9"],
    };

    /// <summary>Gets the resource key of the curve color of <paramref name="kind"/>, e.g. <c>MetricColorCalls</c>.</summary>
    public static string Key(MetricKind kind) => "MetricColor" + kind;

    /// <summary>Gets the curve color of every key figure in <paramref name="palette"/>.</summary>
    public static IReadOnlyDictionary<MetricKind, RgbColor> For(PaletteKind palette)
    {
        var colors = Hex[palette];
        return Enum.GetValues<MetricKind>().ToDictionary(kind => kind, kind => RgbColor.Parse(colors[(int)kind]));
    }
}
