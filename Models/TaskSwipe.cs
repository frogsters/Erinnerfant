namespace Erinnerfant.Models;

/// <summary>What a horizontal swipe on a task card does (issue #152).</summary>
public enum TaskSwipeAction
{
    /// <summary>Nothing: the card does not offer the action of that direction.</summary>
    None = 0,

    /// <summary>Swipe to the left: hides the card for good ("Ausblenden").</summary>
    Dismiss = 1,

    /// <summary>Swipe to the right: parks the card for a few hours ("Später erinnern").</summary>
    Later = 2
}

/// <summary>
/// Pure rules for swiping a task card of the tasks page (issue #152): a swipe to the left hides the card, a swipe to the
/// right parks it, and only in a direction whose action the card offers in its menu.
/// </summary>
public static class TaskSwipe
{
    /// <summary>Finger movement in device-independent units a swipe needs to count.</summary>
    public const double MinimumDistance = 72;

    /// <summary>How many times further than vertically the finger has to travel, so scrolling is never a swipe.</summary>
    public const double HorizontalDominance = 2;

    /// <summary>Width of the left screen edge in device-independent units left free for the system back gesture.</summary>
    public const double LeftEdgeWidth = 24;

    /// <summary>Gets the action of a finished swipe.</summary>
    /// <param name="offered">The secondary actions of the card.</param>
    /// <param name="deltaX">Horizontal finger movement; negative to the left.</param>
    /// <param name="deltaY">Vertical finger movement.</param>
    /// <param name="startX">Where the touch started, in device-independent units from the left screen edge; unknown if <c>null</c>.</param>
    public static TaskSwipeAction Resolve(ProactiveCardSecondaryActions offered, double deltaX, double deltaY, double? startX = null)
    {
        if (startX is { } x && x < LeftEdgeWidth)
        {
            return TaskSwipeAction.None;
        }

        var horizontal = Math.Abs(deltaX);
        if (horizontal < MinimumDistance || horizontal < HorizontalDominance * Math.Abs(deltaY))
        {
            return TaskSwipeAction.None;
        }

        if (deltaX < 0)
        {
            return offered.HasFlag(ProactiveCardSecondaryActions.Dismiss) ? TaskSwipeAction.Dismiss : TaskSwipeAction.None;
        }

        return offered.HasFlag(ProactiveCardSecondaryActions.Later) ? TaskSwipeAction.Later : TaskSwipeAction.None;
    }

    /// <summary>
    /// Gets a value indicating whether a touch that moved this far is clearly vertical or diagonal, so the card leaves it to
    /// the scrolling of the page.
    /// </summary>
    public static bool IsScrolling(double deltaX, double deltaY) =>
        Math.Abs(deltaY) >= ScrollSlop && Math.Abs(deltaX) < HorizontalDominance * Math.Abs(deltaY);

    private const double ScrollSlop = 12;
}
