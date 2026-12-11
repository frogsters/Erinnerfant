namespace Erinnerfant.Services.Dashboard;

/// <summary>Size of the full-bleed start page header (issue #29).</summary>
public enum DashboardHeaderMode
{
    /// <summary>At the top without hints: large clock, date and weather.</summary>
    Expanded,

    /// <summary>Hints are shown: a slim bar with time and date above the first hint.</summary>
    NoticeBar,

    /// <summary>Scrolled down: a compact bar with only the time and a small weather icon, no date.</summary>
    Collapsed
}
