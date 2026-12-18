namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Runtime availability of a start-page widget instance (issue #149).
/// </summary>
public enum HomeWidgetAvailability
{
    /// <summary>The widget has content to display and may be rendered.</summary>
    Available = 0,

    /// <summary>The widget has nothing to show right now and takes no space.</summary>
    HiddenNoData = 1,

    /// <summary>The backing app feature is disabled.</summary>
    HiddenFeatureOff = 2,

    /// <summary>A required device permission or mode condition is not met.</summary>
    HiddenPermissionMissing = 3
}
