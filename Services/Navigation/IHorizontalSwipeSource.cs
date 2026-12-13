namespace Erinnerfant.Services.Navigation;

/// <summary>
/// Reports horizontal swipes anywhere on the screen (issue #78). The platform observes the touches of the whole window, so a
/// swipe is recognized no matter which view, scroll view or button lies under the finger; a swipe on the start page opens the
/// app drawer, which a gesture recognizer inside the scroll view could not do reliably on Android.
/// </summary>
public interface IHorizontalSwipeSource
{
    /// <summary>Occurs on the UI thread when a swipe was recognized; a handler that throws never disturbs the touch handling.</summary>
    event EventHandler<HorizontalSwipeDirection>? Swiped;
}

/// <summary>Takes the raw touches of the platform window and recognizes swipes in them.</summary>
public interface IHorizontalSwipeInput
{
    /// <summary>Feeds one touch event; positions in device-independent units.</summary>
    /// <param name="phase">The phase of the touch.</param>
    /// <param name="x">Horizontal position from the left screen edge.</param>
    /// <param name="y">Vertical position from the top screen edge.</param>
    /// <param name="timestampMilliseconds">The time of the event in milliseconds.</param>
    void Feed(TouchPhase phase, double x, double y, long timestampMilliseconds);
}
