namespace Erinnerfant.Services.Theming;

/// <summary>Resource keys of the start page colors, see <see cref="DashboardColors"/>.</summary>
public static class DashboardColorKeys
{
    /// <summary>Background of the full-bleed header.</summary>
    public const string Header = "DashboardHeader";

    /// <summary>Clock and main text on the header.</summary>
    public const string OnHeader = "OnDashboardHeader";

    /// <summary>Date and weather text on the header.</summary>
    public const string OnHeaderSecondary = "OnDashboardHeaderSecondary";

    /// <summary>Flat page background of the simple view and of high contrast.</summary>
    public const string FlatBackground = "DashboardFlatBackground";

    /// <summary>Top stop of the ambient gradient.</summary>
    public const string AmbientTop = "DashboardAmbientTop";

    /// <summary>Middle stop of the ambient gradient.</summary>
    public const string AmbientMiddle = "DashboardAmbientMiddle";

    /// <summary>Bottom stop of the ambient gradient.</summary>
    public const string AmbientBottom = "DashboardAmbientBottom";

    /// <summary>Blue light wave.</summary>
    public const string WaveCool = "DashboardWaveCool";

    /// <summary>Green light wave.</summary>
    public const string WaveFresh = "DashboardWaveFresh";

    /// <summary>Warm light wave.</summary>
    public const string WaveWarm = "DashboardWaveWarm";

    /// <summary>Opacity of the light waves (a <see cref="double"/> resource).</summary>
    public const string WaveOpacity = "DashboardWaveOpacity";

    /// <summary>Line color of the place tile pictures.</summary>
    public const string PlaceArt = "DashboardPlaceArt";

    /// <summary>Brush of <see cref="Header"/> for brush-typed properties.</summary>
    public const string HeaderBrush = "DashboardHeaderBrush";

    /// <summary>Top of the sky behind the elephant (issue #31).</summary>
    public const string SkyTop = "DashboardSkyTop";

    /// <summary>Horizon of the sky behind the elephant.</summary>
    public const string SkyBottom = "DashboardSkyBottom";

    /// <summary>Front hill of the meadow.</summary>
    public const string Meadow = "DashboardMeadow";

    /// <summary>Back hill of the meadow.</summary>
    public const string MeadowShade = "DashboardMeadowShade";

    /// <summary>Front dune of the desert.</summary>
    public const string Desert = "DashboardDesert";

    /// <summary>Back dune of the desert.</summary>
    public const string DesertShade = "DashboardDesertShade";

    /// <summary>Lighter accent fill of the task bar progress, derived from Primary (issue #80).</summary>
    public const string TaskBarProgress = "DashboardTaskBarProgress";

    /// <summary>Faint line above the section titles, derived from the page background (issue #81).</summary>
    public const string SectionDivider = "DashboardSectionDividerColor";
}
