namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// What the start page header shows besides clock and date (issue #31): the sky scene with the elephant and where the
/// weather sits. With the elephant the weather moves beside the clock, freeing the right side of the large header.
/// </summary>
/// <param name="ShowScene">Whether the sky with the landscape is drawn behind the large header.</param>
/// <param name="ShowMascot">Whether the elephant is shown and may move: only while the large header is expanded.</param>
/// <param name="WeatherBesideClock">Whether the weather sits beside the clock instead of on the right.</param>
public sealed record DashboardHeaderLayout(bool ShowScene, bool ShowMascot, bool WeatherBesideClock)
{
    /// <summary>Gets the plain header in the app color with the weather on the right, as without the elephant.</summary>
    public static DashboardHeaderLayout Plain { get; } = new(false, false, false);

    /// <summary>Gets the layout of the given appearance and header size.</summary>
    public static DashboardHeaderLayout Resolve(DashboardAppearance appearance, DashboardHeaderMode mode)
    {
        ArgumentNullException.ThrowIfNull(appearance);
        return appearance.ShowTamagotchi
            ? new DashboardHeaderLayout(ShowScene: true, ShowMascot: mode == DashboardHeaderMode.Expanded, WeatherBesideClock: true)
            : Plain;
    }
}
