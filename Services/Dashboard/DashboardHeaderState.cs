namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Decides the size of the start page header from the scroll position and the visible hints (issue #29). The header
/// collapses after a noticeable scroll and only expands again close to the top, so it never flickers in between.
/// </summary>
/// <remarks>
/// The header lies over the scrolling content (issue #114). While it gives up height when collapsing, it collapses only
/// after that height has scrolled under it and expands as soon as it comes back, so the slim bar never leaves an empty
/// gap above the content.
/// </remarks>
public sealed class DashboardHeaderState
{
    /// <summary>Smallest scroll offset, in device-independent units, beyond which the header collapses.</summary>
    public const double CollapseOffset = 64;

    /// <summary>Smallest scroll offset at or below which the header expands again.</summary>
    public const double ExpandOffset = 12;

    /// <summary>Least scroll distance between expanding and collapsing, so a resting finger does not toggle the header.</summary>
    public const double Hysteresis = 16;

    private double _offset;

    /// <summary>Gets the height the header gives up when it collapses, in device-independent units.</summary>
    public double CollapseDistance { get; private set; }

    /// <summary>Gets the scroll offset beyond which the header collapses.</summary>
    public double CollapseThreshold => Math.Max(CollapseOffset, CollapseDistance + Hysteresis);

    /// <summary>Gets the scroll offset at or below which the header expands again.</summary>
    public double ExpandThreshold => Math.Max(ExpandOffset, CollapseDistance);

    /// <summary>Gets a value indicating whether the page is scrolled down far enough to collapse the header.</summary>
    public bool IsScrolledDown { get; private set; }

    /// <summary>Gets a value indicating whether hints are shown above the page content.</summary>
    public bool HasNotices { get; private set; }

    /// <summary>Gets the resulting header size.</summary>
    public DashboardHeaderMode Mode => Resolve(HasNotices, IsScrolledDown);

    /// <summary>Gets the header size for the given situation; scrolling wins over hints.</summary>
    public static DashboardHeaderMode Resolve(bool hasNotices, bool isScrolledDown) =>
        isScrolledDown ? DashboardHeaderMode.Collapsed
        : hasNotices ? DashboardHeaderMode.NoticeBar
        : DashboardHeaderMode.Expanded;

    /// <summary>Applies a new vertical scroll offset.</summary>
    /// <returns><c>true</c> if <see cref="Mode"/> changed.</returns>
    public bool UpdateScroll(double offset)
    {
        var previous = Mode;
        _offset = offset;
        if (!IsScrolledDown && offset > CollapseThreshold)
        {
            IsScrolledDown = true;
        }
        else if (IsScrolledDown && offset <= ExpandThreshold)
        {
            IsScrolledDown = false;
        }

        return Mode != previous;
    }

    /// <summary>Applies the height the header gives up when it collapses and checks the last scroll offset against it.</summary>
    /// <returns><c>true</c> if <see cref="Mode"/> changed.</returns>
    public bool UpdateCollapseDistance(double distance)
    {
        CollapseDistance = Math.Max(0, distance);
        return UpdateScroll(_offset);
    }

    /// <summary>Applies whether hints are shown.</summary>
    /// <returns><c>true</c> if <see cref="Mode"/> changed.</returns>
    public bool UpdateNotices(bool hasNotices)
    {
        var previous = Mode;
        HasNotices = hasNotices;
        return Mode != previous;
    }
}
