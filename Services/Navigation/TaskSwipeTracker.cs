using Erinnerfant.Models;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Follows one touch on a task card and decides whether it ends as a swipe (issue #152). Pure logic without platform
/// types. Once a touch moves clearly vertically it belongs to the scrolling of the page and can no longer become a swipe,
/// even if it turns sideways later. A swipe never starts in the left screen edge, which stays free for the back gesture.
/// </summary>
public sealed class TaskSwipeTracker
{
    private double _startX;
    private double _startY;
    private double? _startScreenX;
    private bool _isTracking;
    private bool _isScrolling;

    /// <summary>Starts following a touch.</summary>
    /// <param name="x">Horizontal position inside the card.</param>
    /// <param name="y">Vertical position inside the card.</param>
    /// <param name="screenX">Horizontal position from the left screen edge, if known.</param>
    public void Press(double x, double y, double? screenX)
    {
        _startX = x;
        _startY = y;
        _startScreenX = screenX;
        _isTracking = true;
        _isScrolling = screenX is { } edge && edge < TaskSwipe.LeftEdgeWidth;
    }

    /// <summary>The finger moved; remembers when the movement is clearly a scroll.</summary>
    public void Move(double x, double y)
    {
        if (_isTracking && TaskSwipe.IsScrolling(x - _startX, y - _startY))
        {
            _isScrolling = true;
        }
    }

    /// <summary>The finger was lifted; returns the action of the swipe, or <see cref="TaskSwipeAction.None"/>.</summary>
    public TaskSwipeAction Release(double x, double y, ProactiveCardSecondaryActions offered)
    {
        var action = _isTracking && !_isScrolling
            ? TaskSwipe.Resolve(offered, x - _startX, y - _startY, _startScreenX)
            : TaskSwipeAction.None;
        Cancel();
        return action;
    }

    /// <summary>The touch was cancelled, e.g. the page started scrolling; nothing is a swipe.</summary>
    public void Cancel() => _isTracking = false;
}
