namespace Erinnerfant.Models;

/// <summary>How a widget section of the start page arranges its widgets.</summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored settings never change meaning.</remarks>
public enum DashboardWidgetLayout
{
    /// <summary>One widget per row across the full width.</summary>
    List = 0,

    /// <summary>Two compact widgets side by side.</summary>
    Grid = 1
}
