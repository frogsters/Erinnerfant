using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Guards the unified widget interaction pattern of issues #24 and #25.</summary>
public sealed class WidgetInteractionStateTests : IDisposable
{
    private static readonly TimeSpan LongPress = WidgetInteractionState.DefaultLongPressDuration;
    private static readonly TimeSpan HideDelay = WidgetInteractionState.DefaultArrowsHideDelay;

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 15, 0, 0, TimeSpan.Zero));
    private readonly WidgetInteractionState _state;
    private int _longPresses;

    public WidgetInteractionStateTests()
    {
        _state = new WidgetInteractionState(_time);
        _state.LongPressed += (_, _) => _longPresses++;
    }

    public void Dispose() => _state.Dispose();

    [Fact]
    public void Defaults_AreAShortLongPressAndArrowsHidingAfterAFewSeconds()
    {
        Assert.InRange(LongPress, TimeSpan.FromMilliseconds(400), TimeSpan.FromMilliseconds(800));
        Assert.InRange(HideDelay, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Arrows_AreHiddenUntilTheWidgetIsUsed()
    {
        _state.SupportsNavigation = true;

        Assert.False(_state.AreArrowsVisible);
        Assert.False(_state.IsPreviousArrowVisible);
        Assert.False(_state.IsNextArrowVisible);
    }

    [Fact]
    public void Arrows_AppearOnTouchAndHideAfterInactivity()
    {
        _state.SupportsNavigation = true;

        _state.Press(10, 10);
        _state.Release();

        Assert.True(_state.AreArrowsVisible);
        _time.Advance(HideDelay - TimeSpan.FromMilliseconds(1));
        Assert.True(_state.AreArrowsVisible);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.False(_state.AreArrowsVisible);
    }

    [Fact]
    public void EveryNavigation_KeepsTheArrowsLonger()
    {
        _state.SupportsNavigation = true;
        _state.Navigated();

        _time.Advance(HideDelay - TimeSpan.FromSeconds(1));
        _state.Navigated();
        _time.Advance(HideDelay - TimeSpan.FromSeconds(1));

        Assert.True(_state.AreArrowsVisible);
    }

    [Fact]
    public void WidgetsWithoutNavigation_NeverShowArrows()
    {
        _state.Press(10, 10);
        _state.Navigated();

        Assert.True(_state.IsInteracting);
        Assert.False(_state.AreArrowsVisible);
    }

    [Fact]
    public void NextArrow_IsHiddenWhenThereIsNoNextDay()
    {
        _state.SupportsNavigation = true;
        _state.CanGoNext = false;
        _state.Navigated();

        Assert.True(_state.IsPreviousArrowVisible);
        Assert.False(_state.IsNextArrowVisible);
    }

    [Fact]
    public void OverlayButton_IsShownOnlyWithSecondaryActions()
    {
        Assert.False(_state.IsOverlayButtonVisible);

        _state.HasSecondaryActions = true;

        Assert.True(_state.IsOverlayButtonVisible);
    }

    [Fact]
    public void OverlayButton_StaysInPlaceWhileSwipingAndAfterTheArrowsHide()
    {
        _state.HasSecondaryActions = true;
        _state.SupportsNavigation = true;

        _state.Press(10, 10);
        _state.Move(200, 12);
        _state.Navigated();
        Assert.True(_state.IsOverlayButtonVisible);

        _time.Advance(HideDelay);
        Assert.True(_state.IsOverlayButtonVisible);
        Assert.False(_state.AreArrowsVisible);
    }

    [Fact]
    public void LongPress_OpensTheSecondaryActionsAndSwallowsTheFollowingTap()
    {
        _state.HasSecondaryActions = true;

        _state.Press(10, 10);
        _time.Advance(LongPress);
        _state.Release();

        Assert.Equal(1, _longPresses);
        Assert.False(_state.TryTakeTap());
        Assert.True(_state.TryTakeTap());
    }

    [Fact]
    public void ShortPress_IsATap()
    {
        _state.HasSecondaryActions = true;

        _state.Press(10, 10);
        _time.Advance(LongPress / 2);
        _state.Release();
        _time.Advance(LongPress);

        Assert.Equal(0, _longPresses);
        Assert.True(_state.TryTakeTap());
    }

    [Fact]
    public void Tap_EndsAPendingLongPressEvenWithoutARelease()
    {
        _state.HasSecondaryActions = true;

        _state.Press(10, 10);
        Assert.True(_state.TryTakeTap());
        _time.Advance(LongPress);

        Assert.Equal(0, _longPresses);
        Assert.True(_state.TryTakeTap());
    }

    [Fact]
    public void LongPress_WithoutSecondaryActions_DoesNothing()
    {
        _state.Press(10, 10);
        _time.Advance(LongPress * 2);

        Assert.Equal(0, _longPresses);
        Assert.True(_state.TryTakeTap());
    }

    [Fact]
    public void MovingTheFinger_IsASwipeAndNeverALongPress()
    {
        _state.HasSecondaryActions = true;

        _state.Press(10, 10);
        _state.Move(10 + WidgetInteractionState.MoveTolerance + 1, 10);
        _time.Advance(LongPress);

        Assert.Equal(0, _longPresses);
    }

    [Fact]
    public void SmallJitter_StillCountsAsLongPress()
    {
        _state.HasSecondaryActions = true;

        _state.Press(10, 10);
        _state.Move(14, 7);
        _time.Advance(LongPress);

        Assert.Equal(1, _longPresses);
    }

    [Fact]
    public void ANewPress_ForgetsAnUnusedLongPress()
    {
        _state.HasSecondaryActions = true;
        _state.Press(10, 10);
        _time.Advance(LongPress);
        _state.Release();

        _state.Press(10, 10);
        _state.Release();

        Assert.True(_state.TryTakeTap());
    }

    [Fact]
    public void TimerCallbacks_RunThroughTheDispatcher()
    {
        var dispatched = 0;
        using var state = new WidgetInteractionState(_time, action =>
        {
            dispatched++;
            action();
        });
        state.HasSecondaryActions = true;

        state.Press(10, 10);
        _time.Advance(HideDelay);

        Assert.Equal(2, dispatched);
        Assert.False(state.IsInteracting);
    }

    [Fact]
    public void Dispose_StopsPendingTimers()
    {
        _state.HasSecondaryActions = true;
        _state.SupportsNavigation = true;
        _state.Press(10, 10);

        _state.Dispose();
        _time.Advance(HideDelay);

        Assert.Equal(0, _longPresses);
        Assert.True(_state.AreArrowsVisible);
    }
}
