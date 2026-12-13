using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Layout sizes of the start page that follow the text size tier in steps instead of proportionally (issue #80):
/// the action buttons "Notiz" and "Tagebuch", the task bar, the Today panel and the header elephant.
/// </summary>
/// <remarks>
/// Touch targets never drop below <see cref="MinimumTouchTarget"/>. The elephant keeps one slightly larger size from
/// "Sehr klein" to "Normal" and grows clearly from "Groß" on.
/// </remarks>
public static class DashboardLayoutMetrics
{
    /// <summary>Smallest touch target of the action buttons and the task bar.</summary>
    public const double MinimumTouchTarget = 48;

    /// <summary>Resource key of the minimum height of the buttons "Notiz" and "Tagebuch".</summary>
    public const string TodayActionMinHeightKey = "TodayActionMinHeight";

    /// <summary>Resource key of the minimum height of the task bar.</summary>
    public const string TaskBarMinHeightKey = "TaskBarMinHeight";

    /// <summary>Resource key of the minimum height of the Today panel.</summary>
    public const string TodayPanelMinHeightKey = "TodayPanelMinHeight";

    /// <summary>Resource key of the width of the header elephant.</summary>
    public const string MascotWidthKey = "DashboardMascotWidth";

    /// <summary>Resource key of the height of the header elephant.</summary>
    public const string MascotHeightKey = "DashboardMascotHeight";

    /// <summary>Resource key of the width of the visitor animals beside the elephant.</summary>
    public const string VisitorsWidthKey = "DashboardVisitorsWidth";

    /// <summary>Resource key of the height of the visitor animals beside the elephant.</summary>
    public const string VisitorsHeightKey = "DashboardVisitorsHeight";

    /// <summary>Resource key of the right margin that places the visitors just left of the elephant.</summary>
    public const string VisitorsRightMarginKey = "DashboardVisitorsRightMargin";

    private const double MascotAspect = 108.0 / 120.0;
    private const double VisitorsWidthRatio = 76.0 / 120.0;
    private const double VisitorsHeightRatio = 40.0 / 120.0;
    private const double VisitorsRightRatio = 122.0 / 120.0;

    /// <summary>Gets whether the buttons "Notiz" and "Tagebuch" stand one beneath the other instead of side by side.</summary>
    /// <remarks>
    /// From "Groß" on, "Tagebuch" no longer fits half the width of a 360 dp phone and would break inside the word.
    /// </remarks>
    public static bool StacksTodayActions(TextScale scale) => scale is TextScale.Large or TextScale.ExtraLarge;

    /// <summary>Gets the minimum height of the buttons "Notiz" and "Tagebuch".</summary>
    public static double GetTodayActionMinHeight(TextScale scale) => scale switch
    {
        TextScale.ExtraSmall or TextScale.Small => MinimumTouchTarget,
        TextScale.Normal => 52,
        _ => 56
    };

    /// <summary>Gets the minimum height of the task bar.</summary>
    public static double GetTaskBarMinHeight(TextScale scale) => scale switch
    {
        TextScale.ExtraSmall or TextScale.Small => 56,
        TextScale.Normal => 64,
        _ => 72
    };

    /// <summary>
    /// Gets the minimum height of the Today panel: room for two summary lines and the button row, or both buttons
    /// beneath each other from "Groß" on. The panel grows beyond it when larger system text needs more room.
    /// </summary>
    public static double GetTodayPanelMinHeight(TextScale scale) => scale switch
    {
        TextScale.Large => 208,
        TextScale.ExtraLarge => 232,
        _ => 136
    };

    /// <summary>Gets the width of the header elephant.</summary>
    public static double GetMascotWidth(TextScale scale) => scale switch
    {
        TextScale.Large => 156,
        TextScale.ExtraLarge => 168,
        _ => 136
    };

    /// <summary>Gets the height of the header elephant, keeping its proportions.</summary>
    public static double GetMascotHeight(TextScale scale) => Math.Round(GetMascotWidth(scale) * MascotAspect);

    /// <summary>Gets every layout resource of <paramref name="scale"/>, keyed by the resource keys of this class.</summary>
    public static IReadOnlyDictionary<string, object> GetResources(TextScale scale)
    {
        var mascotWidth = GetMascotWidth(scale);
        return new Dictionary<string, object>
        {
            [TodayActionMinHeightKey] = GetTodayActionMinHeight(scale),
            [TaskBarMinHeightKey] = GetTaskBarMinHeight(scale),
            [TodayPanelMinHeightKey] = GetTodayPanelMinHeight(scale),
            [MascotWidthKey] = mascotWidth,
            [MascotHeightKey] = GetMascotHeight(scale),
            [VisitorsWidthKey] = Math.Round(mascotWidth * VisitorsWidthRatio),
            [VisitorsHeightKey] = Math.Round(mascotWidth * VisitorsHeightRatio),
            [VisitorsRightMarginKey] = Math.Round(mascotWidth * VisitorsRightRatio),
        };
    }
}
