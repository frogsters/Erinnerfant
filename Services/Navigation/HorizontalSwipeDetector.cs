namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Recognizes a horizontal swipe from the touch stream of a whole screen (issue #78). Pure logic without platform types: a
/// swipe is a quick touch that travels far enough and clearly more horizontally than vertically, and does not start in the
/// free left edge. Slow drags and vertical scrolling are never swipes.
/// </summary>
public sealed class HorizontalSwipeDetector
{
    private readonly SwipeThresholds _thresholds;
    private (double X, double Y, long Time)? _start;

    /// <summary>
    /// Initializes a new instance of the <see cref="HorizontalSwipeDetector"/> class.
    /// </summary>
    /// <param name="thresholds">What counts as a swipe; the defaults if <c>null</c>.</param>
    public HorizontalSwipeDetector(SwipeThresholds? thresholds = null) => _thresholds = thresholds ?? new SwipeThresholds();

    /// <summary>
    /// Feeds one touch event and returns the swipe it completes, if any.
    /// </summary>
    /// <param name="phase">The phase of the touch.</param>
    /// <param name="x">Horizontal position on the screen, in device-independent units from the left edge.</param>
    /// <param name="y">Vertical position on the screen, in device-independent units.</param>
    /// <param name="timestampMilliseconds">The time of the event in milliseconds, from any monotonic clock.</param>
    public HorizontalSwipeDirection? Feed(TouchPhase phase, double x, double y, long timestampMilliseconds)
    {
        switch (phase)
        {
            case TouchPhase.Down:
                _start = x < _thresholds.LeftEdgeWidth ? null : (x, y, timestampMilliseconds);
                return null;
            case TouchPhase.Up:
                var start = _start;
                _start = null;
                return start is { } s ? Evaluate(s, x, y, timestampMilliseconds) : null;
            case TouchPhase.Cancel:
                _start = null;
                return null;
            default:
                return null;
        }
    }

    private HorizontalSwipeDirection? Evaluate((double X, double Y, long Time) start, double x, double y, long end)
    {
        var dx = x - start.X;
        var dy = y - start.Y;
        var elapsed = TimeSpan.FromMilliseconds(end - start.Time);
        if (elapsed <= TimeSpan.Zero || elapsed > _thresholds.LongestDuration)
        {
            return null;
        }

        var distance = Math.Abs(dx);
        var velocity = distance / elapsed.TotalSeconds;
        var isSwipe = distance >= _thresholds.MinDistance
            && distance >= _thresholds.HorizontalDominance * Math.Abs(dy)
            && velocity >= _thresholds.MinVelocity;
        if (!isSwipe)
        {
            return null;
        }

        return dx < 0 ? HorizontalSwipeDirection.Left : HorizontalSwipeDirection.Right;
    }
}
