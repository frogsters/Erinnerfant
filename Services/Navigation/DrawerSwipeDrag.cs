namespace Erinnerfant.Services.Navigation;

/// <summary>What the app drawer should do after the finger moved or was lifted (issue #156).</summary>
public enum DrawerDragState
{
    /// <summary>Nothing decided yet; the drawer stays where it is and the page may still scroll.</summary>
    Undecided = 0,

    /// <summary>The touch belongs to scrolling, to the back gesture, or cannot move the drawer; the drawer stays where it is.</summary>
    Ignored = 1,

    /// <summary>The drawer follows the finger horizontally; the page must not scroll.</summary>
    Dragging = 2
}

/// <summary>
/// Follows one touch that may pull the app drawer in or out (issue #156). Pure logic without platform types, using the
/// same direction rules as the task cards (<see cref="HorizontalDrag"/>).
/// While the drawer is closed, only a movement to the left pulls it in; while it is open, only a movement to the right
/// pushes it out. A movement the other way never starts a drag. On release the drawer opens or closes when it was pulled
/// far enough, or when the finger was flung in that direction; otherwise it returns to where it was.
/// </summary>
public sealed class DrawerSwipeDrag
{
    /// <summary>The share of the drawer width the finger has to pull the drawer to complete the movement.</summary>
    public const double CommitFraction = 0.35;

    /// <summary>The slowest fling in device-independent units per second that completes the movement regardless of distance.</summary>
    public const double FlingVelocity = 600;

    /// <summary>The shortest pull in device-independent units a fling needs, so a twitch at the end of a tap is no fling.</summary>
    public const double MinFlingDistance = 24;

    /// <summary>The time window in milliseconds before the release in which the fling velocity is measured.</summary>
    public const long VelocityWindowMilliseconds = 100;

    private readonly List<(double X, long Time)> _samples = [];
    private double _startX;
    private double _startY;
    private double _originX;
    private double _x;
    private double _width = 1;
    private bool _opensDrawer;
    private bool _blocked;

    /// <summary>Gets the current state of the touch.</summary>
    public DrawerDragState State { get; private set; }

    /// <summary>Gets a value indicating whether the drawer is being dragged.</summary>
    public bool IsDragging => State == DrawerDragState.Dragging;

    /// <summary>Gets how far the drawer is open, from 0 (closed, off the right edge) to 1 (fully open).</summary>
    public double Progress { get; private set; }

    /// <summary>Gets a value indicating whether the touch started while the drawer was open.</summary>
    public bool StartedOpen => !_opensDrawer;

    /// <summary>Starts following a touch.</summary>
    /// <param name="x">Horizontal position, in device-independent units.</param>
    /// <param name="y">Vertical position, in device-independent units.</param>
    /// <param name="screenX">Horizontal position from the left screen edge, if known.</param>
    /// <param name="timestampMilliseconds">The time of the touch in milliseconds.</param>
    /// <param name="drawerOpen">Whether the drawer is open.</param>
    /// <param name="canMove">Whether the drawer may be moved at all, e.g. not while an overlay is open or no app is offered.</param>
    /// <param name="width">The width of the drawer in device-independent units.</param>
    public void Press(double x, double y, double? screenX, long timestampMilliseconds, bool drawerOpen, bool canMove, double width)
    {
        _startX = x;
        _startY = y;
        _originX = x;
        _x = x;
        _width = width > 0 ? width : 1;
        _opensDrawer = !drawerOpen;
        _blocked = !canMove || HorizontalDrag.StartsInBackEdge(screenX);
        _samples.Clear();
        _samples.Add((x, timestampMilliseconds));
        Progress = drawerOpen ? 1 : 0;
        State = _blocked ? DrawerDragState.Ignored : DrawerDragState.Undecided;
    }

    /// <summary>The finger moved; returns the new state.</summary>
    public DrawerDragState Move(double x, double y, long timestampMilliseconds)
    {
        if (State == DrawerDragState.Ignored)
        {
            return State;
        }

        _x = x;
        _samples.Add((x, timestampMilliseconds));
        var deltaX = x - _startX;
        var deltaY = y - _startY;
        if (State == DrawerDragState.Undecided)
        {
            if (!HorizontalDrag.IsBeyondSlop(deltaX, deltaY))
            {
                return State;
            }

            var towardsDrawer = _opensDrawer ? deltaX < 0 : deltaX > 0;
            if (!HorizontalDrag.IsHorizontal(deltaX, deltaY) || !towardsDrawer)
            {
                State = DrawerDragState.Ignored;
                return State;
            }

            State = DrawerDragState.Dragging;
            _originX = x;
        }

        var pulled = _opensDrawer ? _originX - x : x - _originX;
        var startProgress = _opensDrawer ? 0 : 1;
        Progress = Math.Clamp(startProgress + (_opensDrawer ? pulled : -pulled) / _width, 0, 1);
        return State;
    }

    /// <summary>
    /// The finger was lifted; returns <c>true</c> if the drawer ends open, <c>false</c> if it ends closed, or <c>null</c>
    /// when the touch was no drag and the drawer stays as it was.
    /// </summary>
    public bool? Release(double x, long timestampMilliseconds)
    {
        if (State != DrawerDragState.Dragging)
        {
            Reset();
            return null;
        }

        Move(x, _startY, timestampMilliseconds);
        var velocity = Velocity(timestampMilliseconds);
        var pulled = Math.Abs(x - _originX);
        bool open;
        if (pulled >= MinFlingDistance && Math.Abs(velocity) >= FlingVelocity)
        {
            // A fling decides by its direction: to the left opens, to the right closes.
            open = velocity < 0;
        }
        else
        {
            open = _opensDrawer ? Progress >= CommitFraction : Progress > 1 - CommitFraction;
        }

        Reset();
        return open;
    }

    /// <summary>The touch was cancelled, e.g. by the system; the drawer returns to where it was.</summary>
    public void Cancel() => Reset();

    private double Velocity(long now)
    {
        var oldest = _samples[^1];
        for (var i = _samples.Count - 1; i >= 0; i--)
        {
            oldest = _samples[i];
            if (now - _samples[i].Time >= VelocityWindowMilliseconds)
            {
                break;
            }
        }

        var elapsed = now - oldest.Time;
        return elapsed > 0 ? (_x - oldest.X) * 1000d / elapsed : 0;
    }

    private void Reset()
    {
        State = DrawerDragState.Undecided;
        _samples.Clear();
    }
}
