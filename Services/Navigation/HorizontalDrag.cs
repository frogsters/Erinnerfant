using Erinnerfant.Models;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Shared rules for a touch that may become a horizontal drag (issues #152, #156): task cards and the app drawer decide
/// the same way whether a movement is clearly sideways, so scrolling keeps priority and the left screen edge stays free
/// for the system back gesture.
/// </summary>
public static class HorizontalDrag
{
    /// <summary>Finger movement in device-independent units before the direction is decided.</summary>
    public const double DirectionSlop = 10;

    /// <summary>Width of the left screen edge in device-independent units left free for the system back gesture.</summary>
    public const double LeftEdgeWidth = TaskSwipe.LeftEdgeWidth;

    /// <summary>Gets a value indicating whether the finger moved far enough for the direction to be decided.</summary>
    public static bool IsBeyondSlop(double deltaX, double deltaY) =>
        Math.Max(Math.Abs(deltaX), Math.Abs(deltaY)) >= DirectionSlop;

    /// <summary>Gets a value indicating whether the movement is clearly horizontal rather than vertical or diagonal.</summary>
    public static bool IsHorizontal(double deltaX, double deltaY) =>
        Math.Abs(deltaX) >= TaskSwipe.HorizontalDominance * Math.Abs(deltaY);

    /// <summary>Gets a value indicating whether a touch started in the left edge that belongs to the back gesture.</summary>
    /// <param name="screenX">Where the touch started, in device-independent units from the left screen edge; unknown if <c>null</c>.</param>
    public static bool StartsInBackEdge(double? screenX) => screenX is { } x && x < LeftEdgeWidth;
}
