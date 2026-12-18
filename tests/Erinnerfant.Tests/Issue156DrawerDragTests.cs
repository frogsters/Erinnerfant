using Erinnerfant.Services.Navigation;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The app drawer following the finger while it is pulled in or pushed out (issue #156).</summary>
public sealed class Issue156DrawerDragTests
{
    private const double Width = 400;

    private static DrawerSwipeDrag Start(bool drawerOpen, bool canMove = true, double screenX = 200)
    {
        var drag = new DrawerSwipeDrag();
        drag.Press(screenX, 400, screenX, 0, drawerOpen, canMove, Width);
        return drag;
    }

    [Fact]
    public void PullingLeft_WhileClosed_MovesTheDrawerInWithTheFinger()
    {
        var drag = Start(drawerOpen: false);
        Assert.Equal(DrawerDragState.Undecided, drag.Move(195, 401, 20));
        Assert.Equal(DrawerDragState.Dragging, drag.Move(188, 402, 40));
        Assert.Equal(0, drag.Progress, 3);

        drag.Move(88, 402, 200);
        Assert.Equal(0.25, drag.Progress, 3);
    }

    [Fact]
    public void PushingRight_WhileOpen_MovesTheDrawerOutWithTheFinger()
    {
        var drag = Start(drawerOpen: true);
        Assert.Equal(1, drag.Progress);
        Assert.Equal(DrawerDragState.Dragging, drag.Move(212, 400, 40));
        drag.Move(312, 400, 200);
        Assert.Equal(0.75, drag.Progress, 3);
    }

    [Fact]
    public void VerticalScrolling_NeverMovesTheDrawer()
    {
        var drag = Start(drawerOpen: false);
        Assert.Equal(DrawerDragState.Ignored, drag.Move(190, 460, 40));
        Assert.Equal(DrawerDragState.Ignored, drag.Move(40, 470, 120));
        Assert.Null(drag.Release(40, 140));
    }

    [Theory]
    [InlineData(false, 300)]
    [InlineData(true, 100)]
    public void MovingAwayFromTheDrawer_NeverStartsADrag(bool drawerOpen, double x)
    {
        var drag = Start(drawerOpen);
        Assert.Equal(DrawerDragState.Ignored, drag.Move(x, 400, 40));
        Assert.Null(drag.Release(x, 60));
    }

    [Fact]
    public void TouchStartingInTheLeftEdge_IsLeftToTheBackGesture()
    {
        var drag = Start(drawerOpen: true, screenX: 10);
        Assert.Equal(DrawerDragState.Ignored, drag.Move(60, 400, 40));
        Assert.Equal(DrawerDragState.Ignored, drag.Move(200, 400, 80));
    }

    [Fact]
    public void WhileTheDrawerMayNotMove_NothingHappens()
    {
        var drag = Start(drawerOpen: false, canMove: false);
        Assert.Equal(DrawerDragState.Ignored, drag.Move(50, 400, 40));
    }

    [Fact]
    public void ReleasedPastTheThreshold_OpensTheDrawer()
    {
        var drag = Start(drawerOpen: false);
        drag.Move(188, 400, 100);
        drag.Move(40, 400, 900);
        drag.Move(40, 400, 1300);
        Assert.True(drag.Release(40, 1400));
    }

    [Fact]
    public void ReleasedBeforeTheThreshold_SnapsBackClosed()
    {
        var drag = Start(drawerOpen: false);
        drag.Move(188, 400, 100);
        drag.Move(120, 400, 900);
        drag.Move(120, 400, 1300);
        Assert.False(drag.Release(120, 1400));
    }

    [Fact]
    public void ShortFlingToTheLeft_OpensTheDrawer()
    {
        var drag = Start(drawerOpen: false);
        drag.Move(188, 400, 20);
        drag.Move(150, 400, 50);
        Assert.True(drag.Release(110, 80));
    }

    [Fact]
    public void FlingBackToTheRight_ClosesTheDrawerAgainEvenWhenPulledFar()
    {
        var drag = Start(drawerOpen: false);
        drag.Move(188, 400, 20);
        drag.Move(20, 400, 300);
        drag.Move(60, 400, 330);
        Assert.False(drag.Release(100, 360));
    }

    [Fact]
    public void OpenDrawer_PushedFarEnough_Closes()
    {
        var drag = Start(drawerOpen: true);
        drag.Move(212, 400, 100);
        drag.Move(370, 400, 900);
        drag.Move(370, 400, 1300);
        Assert.False(drag.Release(370, 1400));
    }

    [Fact]
    public void OpenDrawer_PushedOnlyALittle_StaysOpen()
    {
        var drag = Start(drawerOpen: true);
        drag.Move(212, 400, 100);
        drag.Move(270, 400, 900);
        drag.Move(270, 400, 1300);
        Assert.True(drag.Release(270, 1400));
    }

    [Fact]
    public void Progress_NeverLeavesTheScreen()
    {
        var drag = Start(drawerOpen: false);
        drag.Move(188, 400, 20);
        drag.Move(-300, 400, 200);
        Assert.Equal(1, drag.Progress);
        drag.Move(600, 400, 300);
        Assert.Equal(0, drag.Progress);
    }

    private sealed class FakeHost : IDrawerDragHost
    {
        public bool IsDrawerOpen { get; set; }

        public bool CanMoveDrawer { get; set; } = true;

        public double DrawerWidth => Width;

        public bool AnimationsEnabled => true;

        public int Begins { get; private set; }

        public bool? EndedOpen { get; private set; }

        public void BeginDrawerDrag() => Begins++;

        public void MoveDrawer(double progress)
        {
        }

        public void EndDrawerDrag(bool open) => EndedOpen = open;
    }

    [Fact]
    public void Controller_TakesTheTouchOnlyOnceTheDrawerIsDragged()
    {
        var controller = new DrawerDragController(NullLogger<DrawerDragController>.Instance);
        var host = new FakeHost();
        Assert.False(controller.HasHost);
        Assert.False(controller.Feed(TouchPhase.Down, 300, 400, 0, out _));

        controller.Attach(host);
        Assert.False(controller.Feed(TouchPhase.Down, 300, 400, 0, out _));
        Assert.False(controller.Feed(TouchPhase.Move, 296, 402, 20, out var started));
        Assert.False(started);
        Assert.True(controller.Feed(TouchPhase.Move, 285, 402, 40, out started));
        Assert.True(started);
        Assert.Equal(1, host.Begins);
        Assert.True(controller.Feed(TouchPhase.Move, 100, 402, 200, out started));
        Assert.False(started);
        Assert.True(controller.Feed(TouchPhase.Up, 20, 402, 260, out _));
        Assert.True(host.EndedOpen);
    }

    [Fact]
    public void Controller_LeavesScrollingAndTapsToTheViews()
    {
        var controller = new DrawerDragController(NullLogger<DrawerDragController>.Instance);
        controller.Attach(new FakeHost());
        controller.Feed(TouchPhase.Down, 300, 400, 0, out _);
        Assert.False(controller.Feed(TouchPhase.Move, 302, 460, 30, out _));
        Assert.False(controller.Feed(TouchPhase.Up, 302, 600, 200, out _));
    }

    [Fact]
    public void Controller_CancelledDrag_ReturnsTheDrawerToWhereItWas()
    {
        var controller = new DrawerDragController(NullLogger<DrawerDragController>.Instance);
        var host = new FakeHost { IsDrawerOpen = true };
        controller.Attach(host);
        controller.Feed(TouchPhase.Down, 100, 400, 0, out _);
        Assert.True(controller.Feed(TouchPhase.Move, 130, 400, 30, out _));
        Assert.True(controller.Feed(TouchPhase.Cancel, 300, 400, 60, out _));
        Assert.True(host.EndedOpen);
    }

    [Fact]
    public void Controller_AfterTheStartPageIsLeft_InterceptsNothing()
    {
        var controller = new DrawerDragController(NullLogger<DrawerDragController>.Instance);
        var host = new FakeHost();
        controller.Attach(host);
        controller.Detach(host);
        Assert.False(controller.HasHost);
        controller.Feed(TouchPhase.Down, 300, 400, 0, out _);
        Assert.False(controller.Feed(TouchPhase.Move, 200, 400, 30, out _));
    }
}
