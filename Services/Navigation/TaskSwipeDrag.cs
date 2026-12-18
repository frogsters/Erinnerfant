using Erinnerfant.Models;

namespace Erinnerfant.Services.Navigation;

/// <summary>What the card should do after the finger moved or was lifted (issue #152).</summary>
public enum TaskSwipeDragState
{
    /// <summary>Nothing decided yet; the card stays in place and the page may still scroll.</summary>
    Undecided = 0,

    /// <summary>The touch belongs to the vertical scrolling of the page; the card stays in place.</summary>
    Scrolling = 1,

    /// <summary>The card follows the finger horizontally; the page must not scroll.</summary>
    Dragging = 2
}

/// <summary>
/// Follows one touch on a task card while it is dragged sideways (issue #152). Pure logic without platform types.
/// The card starts following the finger once the movement is clearly horizontal; once the touch moved clearly vertically
/// it belongs to scrolling and never becomes a drag. A drag never starts in the left screen edge, which stays free for
/// the back gesture. Directions whose action the card does not offer only give way a little.
/// </summary>
public sealed class TaskSwipeDrag
{
    /// <summary>Finger movement in device-independent units before the direction is decided.</summary>
    public const double DirectionSlop = 10;

    /// <summary>How far in device-independent units the card has to be dragged to run its action.</summary>
    public const double CommitDistance = 96;

    /// <summary>The share of the finger movement the card follows in a direction it does not offer.</summary>
    public const double ResistanceFactor = 0.25;

    /// <summary>The furthest in device-independent units the card gives way in a direction it does not offer.</summary>
    public const double MaxResistance = 28;

    private double _startX;
    private double _startY;
    private double _deltaX;
    private bool _edgeBlocked;
    private bool _isTracking;

    /// <summary>Gets the current state of the touch.</summary>
    public TaskSwipeDragState State { get; private set; }

    /// <summary>Gets a value indicating whether the card is being dragged.</summary>
    public bool IsDragging => State == TaskSwipeDragState.Dragging;

    /// <summary>Gets how far the card is moved, in device-independent units; negative to the left.</summary>
    public double Offset { get; private set; }

    /// <summary>Starts following a touch.</summary>
    /// <param name="x">Horizontal position, in device-independent units.</param>
    /// <param name="y">Vertical position, in device-independent units.</param>
    /// <param name="screenX">Horizontal position from the left screen edge, if known.</param>
    public void Press(double x, double y, double? screenX)
    {
        _startX = x;
        _startY = y;
        _deltaX = 0;
        Offset = 0;
        _edgeBlocked = screenX is { } edge && edge < TaskSwipe.LeftEdgeWidth;
        _isTracking = true;
        State = _edgeBlocked ? TaskSwipeDragState.Scrolling : TaskSwipeDragState.Undecided;
    }

    /// <summary>The finger moved; returns the new state.</summary>
    public TaskSwipeDragState Move(double x, double y, ProactiveCardSecondaryActions offered)
    {
        if (!_isTracking || State == TaskSwipeDragState.Scrolling)
        {
            return State;
        }

        _deltaX = x - _startX;
        var deltaY = y - _startY;
        if (State == TaskSwipeDragState.Undecided)
        {
            var horizontal = Math.Abs(_deltaX);
            var vertical = Math.Abs(deltaY);
            if (Math.Max(horizontal, vertical) < DirectionSlop)
            {
                return State;
            }

            State = horizontal >= TaskSwipe.HorizontalDominance * vertical
                ? TaskSwipeDragState.Dragging
                : TaskSwipeDragState.Scrolling;
        }

        if (State == TaskSwipeDragState.Dragging)
        {
            Offset = DisplayOffset(offered);
        }

        return State;
    }

    /// <summary>
    /// The finger was lifted; returns the action to run, or <see cref="TaskSwipeAction.None"/> when the card snaps back.
    /// </summary>
    public TaskSwipeAction Release(ProactiveCardSecondaryActions offered)
    {
        var action = TaskSwipeAction.None;
        if (State == TaskSwipeDragState.Dragging && Math.Abs(_deltaX) >= CommitDistance)
        {
            if (_deltaX < 0 && offered.HasFlag(ProactiveCardSecondaryActions.Dismiss))
            {
                action = TaskSwipeAction.Dismiss;
            }
            else if (_deltaX > 0 && offered.HasFlag(ProactiveCardSecondaryActions.Later))
            {
                action = TaskSwipeAction.Later;
            }
        }

        Cancel();
        return action;
    }

    /// <summary>The touch was cancelled, e.g. by the page or the system; the card snaps back.</summary>
    public void Cancel()
    {
        _isTracking = false;
        State = TaskSwipeDragState.Undecided;
        Offset = 0;
        _deltaX = 0;
    }

    private double DisplayOffset(ProactiveCardSecondaryActions offered)
    {
        var allowed = _deltaX < 0
            ? offered.HasFlag(ProactiveCardSecondaryActions.Dismiss)
            : offered.HasFlag(ProactiveCardSecondaryActions.Later);
        if (allowed || _deltaX == 0)
        {
            return _deltaX;
        }

        return Math.Clamp(_deltaX * ResistanceFactor, -MaxResistance, MaxResistance);
    }
}
