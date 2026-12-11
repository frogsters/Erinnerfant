namespace Erinnerfant.Services.Theming;

/// <summary>
/// The fixed colors of the start page (issue #29) for one palette: the full-bleed header in the app color, the calm
/// red text of the compact help button, the flat background of the simple view and the subtle ambient gradient with
/// its light waves. They do not follow Material You, so the header always keeps the Erinnerfant blue.
/// </summary>
/// <param name="Header">Background of the full-bleed header.</param>
/// <param name="OnHeader">Clock and main text on <paramref name="Header"/>.</param>
/// <param name="OnHeaderSecondary">Date and weather text on <paramref name="Header"/>.</param>
/// <param name="HelpCompactText">Red text of the frameless compact help button.</param>
/// <param name="FlatBackground">Flat page background of the simple view and of high contrast.</param>
/// <param name="AmbientTop">Top stop of the ambient gradient.</param>
/// <param name="AmbientMiddle">Middle stop of the ambient gradient.</param>
/// <param name="AmbientBottom">Bottom stop of the ambient gradient.</param>
/// <param name="WaveCool">Blue light wave.</param>
/// <param name="WaveFresh">Green light wave.</param>
/// <param name="WaveWarm">Warm light wave.</param>
/// <param name="WaveOpacity">Opacity of the light waves; barely visible by design.</param>
/// <param name="PlaceArt">Line color of the pictures behind the place tiles.</param>
public sealed record DashboardColors(
    RgbColor Header,
    RgbColor OnHeader,
    RgbColor OnHeaderSecondary,
    RgbColor HelpCompactText,
    RgbColor FlatBackground,
    RgbColor AmbientTop,
    RgbColor AmbientMiddle,
    RgbColor AmbientBottom,
    RgbColor WaveCool,
    RgbColor WaveFresh,
    RgbColor WaveWarm,
    double WaveOpacity,
    RgbColor PlaceArt)
{
    private static readonly DashboardColors LightNormal = new(
        Header: RgbColor.Parse("#1D5BBF"),
        OnHeader: RgbColor.White,
        OnHeaderSecondary: RgbColor.Parse("#E3EBF9"),
        HelpCompactText: RgbColor.Parse("#B3261E"),
        FlatBackground: RgbColor.Parse("#F6F7F9"),
        AmbientTop: RgbColor.Parse("#EAF1FB"),
        AmbientMiddle: RgbColor.Parse("#F6F7F9"),
        AmbientBottom: RgbColor.Parse("#F0F6F2"),
        WaveCool: RgbColor.Parse("#7FA6E6"),
        WaveFresh: RgbColor.Parse("#7CCBB0"),
        WaveWarm: RgbColor.Parse("#F2C28C"),
        WaveOpacity: 0.16,
        PlaceArt: RgbColor.Parse("#1D5BBF"));

    private static readonly DashboardColors DarkNormal = new(
        Header: RgbColor.Parse("#164A9E"),
        OnHeader: RgbColor.White,
        OnHeaderSecondary: RgbColor.Parse("#DCE6F7"),
        HelpCompactText: RgbColor.Parse("#FF7B72"),
        FlatBackground: RgbColor.Parse("#12161F"),
        AmbientTop: RgbColor.Parse("#101B2E"),
        AmbientMiddle: RgbColor.Parse("#0F161D"),
        AmbientBottom: RgbColor.Parse("#16131C"),
        WaveCool: RgbColor.Parse("#3A6FD0"),
        WaveFresh: RgbColor.Parse("#23977A"),
        WaveWarm: RgbColor.Parse("#C98A4B"),
        WaveOpacity: 0.12,
        PlaceArt: RgbColor.Parse("#8DB6F5"));

    private static readonly DashboardColors LightHigh = new(
        Header: RgbColor.Parse("#0A2A66"),
        OnHeader: RgbColor.White,
        OnHeaderSecondary: RgbColor.White,
        HelpCompactText: RgbColor.Parse("#8C0000"),
        FlatBackground: RgbColor.White,
        AmbientTop: RgbColor.White,
        AmbientMiddle: RgbColor.White,
        AmbientBottom: RgbColor.White,
        WaveCool: RgbColor.White,
        WaveFresh: RgbColor.White,
        WaveWarm: RgbColor.White,
        WaveOpacity: 0,
        PlaceArt: RgbColor.Black);

    private static readonly DashboardColors DarkHigh = new(
        Header: RgbColor.Parse("#0A2A66"),
        OnHeader: RgbColor.White,
        OnHeaderSecondary: RgbColor.White,
        HelpCompactText: RgbColor.Parse("#FF7B72"),
        FlatBackground: RgbColor.Black,
        AmbientTop: RgbColor.Black,
        AmbientMiddle: RgbColor.Black,
        AmbientBottom: RgbColor.Black,
        WaveCool: RgbColor.Black,
        WaveFresh: RgbColor.Black,
        WaveWarm: RgbColor.Black,
        WaveOpacity: 0,
        PlaceArt: RgbColor.White);

    /// <summary>Gets the start page colors of <paramref name="palette"/>.</summary>
    public static DashboardColors For(PaletteKind palette) => palette switch
    {
        PaletteKind.LightNormal => LightNormal,
        PaletteKind.DarkNormal => DarkNormal,
        PaletteKind.LightHigh => LightHigh,
        _ => DarkHigh
    };

    /// <summary>Gets the colors as resources by <see cref="DashboardColorKeys"/> key.</summary>
    public IReadOnlyDictionary<string, RgbColor> ToResources() => new Dictionary<string, RgbColor>
    {
        [DashboardColorKeys.Header] = Header,
        [DashboardColorKeys.OnHeader] = OnHeader,
        [DashboardColorKeys.OnHeaderSecondary] = OnHeaderSecondary,
        [DashboardColorKeys.HelpCompactText] = HelpCompactText,
        [DashboardColorKeys.FlatBackground] = FlatBackground,
        [DashboardColorKeys.AmbientTop] = AmbientTop,
        [DashboardColorKeys.AmbientMiddle] = AmbientMiddle,
        [DashboardColorKeys.AmbientBottom] = AmbientBottom,
        [DashboardColorKeys.WaveCool] = WaveCool,
        [DashboardColorKeys.WaveFresh] = WaveFresh,
        [DashboardColorKeys.WaveWarm] = WaveWarm,
        [DashboardColorKeys.PlaceArt] = PlaceArt
    };

    /// <summary>Gets every color a text may lie on: the gradient stops and each stop under each wave.</summary>
    public IEnumerable<RgbColor> GetAmbientBackgrounds()
    {
        foreach (var stop in new[] { AmbientTop, AmbientMiddle, AmbientBottom })
        {
            yield return stop;
            foreach (var wave in new[] { WaveCool, WaveFresh, WaveWarm })
            {
                yield return stop.Blend(wave, WaveOpacity);
            }
        }
    }
}
