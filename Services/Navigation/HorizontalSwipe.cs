namespace Erinnerfant.Services.Navigation;

/// <summary>The direction a finger moved in a horizontal swipe (issue #78).</summary>
public enum HorizontalSwipeDirection
{
    /// <summary>The finger moved from right to left.</summary>
    Left,

    /// <summary>The finger moved from left to right.</summary>
    Right
}

/// <summary>The phases of a touch the swipe detection follows.</summary>
public enum TouchPhase
{
    /// <summary>The first finger touched the screen.</summary>
    Down,

    /// <summary>The finger moved.</summary>
    Move,

    /// <summary>The finger was lifted.</summary>
    Up,

    /// <summary>The touch was cancelled, or a second finger joined: no swipe.</summary>
    Cancel
}

/// <summary>What counts as a swipe; all distances in device-independent units.</summary>
/// <param name="MinDistance">The fewest units the finger has to travel horizontally.</param>
/// <param name="HorizontalDominance">How many times further than vertically the finger has to travel, so scrolling is never a swipe.</param>
/// <param name="MinVelocity">The slowest average speed, in units per second.</param>
/// <param name="MaxDuration">The longest time from touch to release; slower drags are not swipes.</param>
/// <param name="LeftEdgeWidth">Width of the left screen edge left free for the flyout and system gestures: swipes starting in it are ignored.</param>
public sealed record SwipeThresholds(
    double MinDistance = 80,
    double HorizontalDominance = 2,
    double MinVelocity = 150,
    TimeSpan? MaxDuration = null,
    double LeftEdgeWidth = 24)
{
    /// <summary>Gets the longest time from touch to release.</summary>
    public TimeSpan LongestDuration => MaxDuration ?? TimeSpan.FromMilliseconds(800);
}
