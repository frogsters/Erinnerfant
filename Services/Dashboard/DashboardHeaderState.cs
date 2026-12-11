namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Decides the size of the start page header from the scroll position and the visible hints (issue #29). The header
/// collapses after a noticeable scroll and only expands again close to the top, so it never flickers in between.
/// </summary>
public sealed class DashboardHeaderState
{
    /// <summary>Scroll offset, in device-independent units, beyond which the header collapses.</summary>
    public const double CollapseOffset = 64;

    /// <summary>Scroll offset at or below which the header expands again.</summary>
    public const double ExpandOffset = 12;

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
        if (!IsScrolledDown && offset > CollapseOffset)
        {
            IsScrolledDown = true;
        }
        else if (IsScrolledDown && offset <= ExpandOffset)
        {
            IsScrolledDown = false;
        }

        return Mode != previous;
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
