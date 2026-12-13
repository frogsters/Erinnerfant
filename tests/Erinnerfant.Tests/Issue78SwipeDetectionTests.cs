using Erinnerfant.Services.Navigation;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The recognition of horizontal swipes over the whole window that opens and closes the app drawer (issue #78): the logic is
/// free of platform types, the Android activity only feeds the touches in.
/// </summary>
public sealed class Issue78SwipeDetectionTests
{
    private readonly HorizontalSwipeDetector _detector = new();

    private HorizontalSwipeDirection? Gesture((double X, double Y, long T) from, (double X, double Y, long T) to)
    {
        Assert.Null(_detector.Feed(TouchPhase.Down, from.X, from.Y, from.T));
        _detector.Feed(TouchPhase.Move, (from.X + to.X) / 2, (from.Y + to.Y) / 2, (from.T + to.T) / 2);
        return _detector.Feed(TouchPhase.Up, to.X, to.Y, to.T);
    }

    [Fact]
    public void QuickHorizontalFlingToTheLeft_IsASwipeToTheLeft() =>
        Assert.Equal(HorizontalSwipeDirection.Left, Gesture((300, 400, 0), (150, 410, 200)));

    [Fact]
    public void QuickHorizontalFlingToTheRight_IsASwipeToTheRight() =>
        Assert.Equal(HorizontalSwipeDirection.Right, Gesture((100, 400, 0), (260, 380, 250)));

    [Fact]
    public void TooShortAMovement_IsNoSwipe() =>
        Assert.Null(Gesture((300, 400, 0), (230, 400, 100)));

    [Fact]
    public void ExactlyTheMinimumDistance_IsASwipe() =>
        Assert.Equal(HorizontalSwipeDirection.Left, Gesture((300, 400, 0), (220, 400, 100)));

    [Fact]
    public void VerticalScrolling_IsNoSwipe() =>
        Assert.Null(Gesture((300, 800, 0), (270, 300, 200)));

    [Fact]
    public void DiagonalMovement_IsNoSwipeUnlessClearlyHorizontal()
    {
        Assert.Null(Gesture((300, 400, 0), (180, 330, 200)));
        Assert.Equal(HorizontalSwipeDirection.Left, Gesture((300, 400, 0), (180, 350, 200)));
    }

    [Fact]
    public void SlowDrag_IsNoSwipe()
    {
        Assert.Null(Gesture((300, 400, 0), (150, 400, 1200)));
        Assert.Null(Gesture((300, 400, 0), (150, 400, 801)));
        Assert.Equal(HorizontalSwipeDirection.Left, Gesture((300, 400, 0), (150, 400, 800)));
    }

    [Fact]
    public void TouchStartingInTheLeftEdge_IsLeftToTheFlyoutAndTheSystem()
    {
        Assert.Null(Gesture((10, 400, 0), (200, 400, 200)));
        Assert.Equal(HorizontalSwipeDirection.Right, Gesture((24, 400, 0), (200, 400, 200)));
    }

    [Fact]
    public void SwipeStartingAtTheRightEdge_Counts()
    {
        Assert.Equal(HorizontalSwipeDirection.Left, Gesture((410, 400, 0), (250, 400, 200)));
    }

    [Fact]
    public void CancelledTouchOrASecondFinger_EndsTheGestureWithoutASwipe()
    {
        _detector.Feed(TouchPhase.Down, 300, 400, 0);
        _detector.Feed(TouchPhase.Cancel, 250, 400, 100);

        Assert.Null(_detector.Feed(TouchPhase.Up, 100, 400, 200));
    }

    [Fact]
    public void ReleaseWithoutATouchStart_IsNoSwipe() =>
        Assert.Null(_detector.Feed(TouchPhase.Up, 100, 400, 200));

    [Fact]
    public void EachGestureStandsOnItsOwn()
    {
        Assert.Equal(HorizontalSwipeDirection.Left, Gesture((300, 400, 0), (150, 400, 200)));
        Assert.Null(_detector.Feed(TouchPhase.Up, 100, 400, 400));
        Assert.Equal(HorizontalSwipeDirection.Right, Gesture((100, 400, 1000), (250, 400, 1200)));
    }

    [Fact]
    public void ThresholdsCanBeTightened()
    {
        var strict = new HorizontalSwipeDetector(new SwipeThresholds(MinDistance: 200));
        strict.Feed(TouchPhase.Down, 400, 400, 0);

        Assert.Null(strict.Feed(TouchPhase.Up, 250, 400, 200));
    }

    // The service between the platform and the start page

    [Fact]
    public void Service_RaisesTheRecognizedSwipeToEverySubscriber()
    {
        var service = new HorizontalSwipeService(NullLogger<HorizontalSwipeService>.Instance);
        var heard = new List<HorizontalSwipeDirection>();
        service.Swiped += (_, d) => heard.Add(d);
        service.Swiped += (_, d) => heard.Add(d);

        service.Feed(TouchPhase.Down, 300, 400, 0);
        service.Feed(TouchPhase.Move, 220, 400, 100);
        service.Feed(TouchPhase.Up, 150, 400, 200);

        Assert.Equal([HorizontalSwipeDirection.Left, HorizontalSwipeDirection.Left], heard);
    }

    [Fact]
    public void Service_LogsAFailingHandlerAndStillInformsTheOthers()
    {
        var service = new HorizontalSwipeService(NullLogger<HorizontalSwipeService>.Instance);
        var heard = 0;
        service.Swiped += (_, _) => throw new InvalidOperationException("navigation failed");
        service.Swiped += (_, _) => heard++;

        service.Feed(TouchPhase.Down, 300, 400, 0);
        var exception = Record.Exception(() => service.Feed(TouchPhase.Up, 150, 400, 200));

        Assert.Null(exception);
        Assert.Equal(1, heard);
    }

    [Fact]
    public void Service_RaisesNothingForScrolling()
    {
        var service = new HorizontalSwipeService(NullLogger<HorizontalSwipeService>.Instance);
        var heard = 0;
        service.Swiped += (_, _) => heard++;

        service.Feed(TouchPhase.Down, 300, 800, 0);
        service.Feed(TouchPhase.Up, 290, 300, 200);

        Assert.Equal(0, heard);
    }
}
