using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Navigation;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Swiping task cards to hide or park them, with "Rückgängig" (issue #152).</summary>
public sealed class Issue152TaskSwipeTests
{
    private const ProactiveCardSecondaryActions All =
        ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss;

    private readonly InMemoryCardRepository _repository = new();
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 18, 14, 0, 0, TimeSpan.Zero));
    private readonly CardService _cards;
    private readonly CardFeedViewModel _feed;

    public Issue152TaskSwipeTests()
    {
        _cards = new CardService(_repository, new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
        _feed = new CardFeedViewModel(_cards, new FakeCardAlertCoordinator(), new FakePhoneCallLauncher(), new FakeNavigation(), new FakeDialogService(), new InlineUiDispatcher(), _time, NullLogger<CardFeedViewModel>.Instance);
    }

    [Theory]
    [InlineData(-120, 10, TaskSwipeAction.Dismiss)]
    [InlineData(120, -10, TaskSwipeAction.Later)]
    [InlineData(-40, 0, TaskSwipeAction.None)]
    [InlineData(120, 80, TaskSwipeAction.None)]
    [InlineData(10, 150, TaskSwipeAction.None)]
    public void Swipe_CountsOnlyClearHorizontalMovement(double dx, double dy, TaskSwipeAction expected) =>
        Assert.Equal(expected, TaskSwipe.Resolve(All, dx, dy));

    [Fact]
    public void Swipe_FromTheLeftEdge_IsLeftToTheBackGesture() =>
        Assert.Equal(TaskSwipeAction.None, TaskSwipe.Resolve(All, 150, 0, startX: 10));

    [Fact]
    public void Swipe_OffersOnlyTheDirectionsTheCardAllows()
    {
        Assert.Equal(TaskSwipeAction.None, TaskSwipe.Resolve(ProactiveCardSecondaryActions.Later, -150, 0));
        Assert.Equal(TaskSwipeAction.Later, TaskSwipe.Resolve(ProactiveCardSecondaryActions.Later, 150, 0));
        Assert.Equal(TaskSwipeAction.Dismiss, TaskSwipe.Resolve(ProactiveCardSecondaryActions.Dismiss, -150, 0));
        Assert.Equal(TaskSwipeAction.None, TaskSwipe.Resolve(ProactiveCardSecondaryActions.Dismiss, 150, 0));
        Assert.Equal(TaskSwipeAction.None, TaskSwipe.Resolve(ProactiveCardSecondaryActions.None, -150, 0));
    }

    private static TaskSwipeDrag Drag(ProactiveCardSecondaryActions offered, params (double X, double Y)[] points)
    {
        var drag = new TaskSwipeDrag();
        drag.Press(300, 100, 300);
        foreach (var (x, y) in points)
        {
            drag.Move(x, y, TaskSwipeDirections.From(offered));
        }

        return drag;
    }

    [Fact]
    public void Drag_HorizontalMovement_MakesTheCardFollowTheFinger()
    {
        var drag = Drag(All, (260, 102), (180, 104));

        Assert.True(drag.IsDragging);
        Assert.Equal(-120, drag.Offset);
        Assert.Equal(TaskSwipeAction.Dismiss, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public void Drag_ToTheRight_ParksTheCard()
    {
        var drag = Drag(All, (340, 100), (420, 100));

        Assert.Equal(120, drag.Offset);
        Assert.Equal(TaskSwipeAction.Later, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public void Drag_ReleasedBeforeTheThreshold_SnapsBack()
    {
        var drag = Drag(All, (260, 100), (230, 100));

        Assert.True(drag.IsDragging);
        Assert.Equal(TaskSwipeAction.None, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public void Drag_VerticalMovementFirst_StaysScrollingEvenIfItTurnsSideways()
    {
        var drag = Drag(All, (302, 140), (150, 150));

        Assert.Equal(TaskSwipeDragState.Scrolling, drag.State);
        Assert.Equal(0, drag.Offset);
        Assert.Equal(TaskSwipeAction.None, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public void Drag_DiagonalMovement_StaysScrolling()
    {
        var drag = Drag(All, (250, 140));

        Assert.Equal(TaskSwipeDragState.Scrolling, drag.State);
    }

    [Fact]
    public void Drag_SmallMovement_IsNotDecidedYet()
    {
        var drag = Drag(All, (295, 103));

        Assert.Equal(TaskSwipeDragState.Undecided, drag.State);
        Assert.Equal(TaskSwipeAction.None, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public void Drag_StartingAtTheLeftEdge_IsLeftToTheBackGesture()
    {
        var drag = new TaskSwipeDrag();
        drag.Press(10, 100, 10);
        drag.Move(200, 100, TaskSwipeDirections.From(All));

        Assert.False(drag.IsDragging);
        Assert.Equal(TaskSwipeAction.None, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public void Drag_InADirectionTheCardDoesNotOffer_OnlyGivesWayALittleAndNeverCommits()
    {
        var drag = Drag(ProactiveCardSecondaryActions.Later, (200, 100), (0, 100));

        Assert.True(drag.IsDragging);
        Assert.Equal(-TaskSwipeDrag.MaxResistance, drag.Offset);
        Assert.Equal(TaskSwipeAction.None, drag.Release(TaskSwipeDirections.From(ProactiveCardSecondaryActions.Later)));

        var right = Drag(ProactiveCardSecondaryActions.Dismiss, (400, 100), (600, 100));
        Assert.Equal(TaskSwipeDrag.MaxResistance, right.Offset);
        Assert.Equal(TaskSwipeAction.None, right.Release(TaskSwipeDirections.From(ProactiveCardSecondaryActions.Dismiss)));
    }

    [Fact]
    public void Drag_QuizInvitation_CanOnlyBeDraggedToTheRight()
    {
        var left = Drag(ProactiveCardSecondaryActions.Later, (150, 100));
        Assert.True(left.Offset > -TaskSwipeDrag.MaxResistance - 0.01 && left.Offset < 0);
        Assert.Equal(TaskSwipeAction.None, left.Release(TaskSwipeDirections.From(ProactiveCardSecondaryActions.Later)));

        var right = Drag(ProactiveCardSecondaryActions.Later, (450, 100));
        Assert.Equal(150, right.Offset);
        Assert.Equal(TaskSwipeAction.Later, right.Release(TaskSwipeDirections.From(ProactiveCardSecondaryActions.Later)));
    }

    [Fact]
    public void Drag_Cancelled_SnapsBackAndIgnoresLaterMoves()
    {
        var drag = Drag(All, (150, 100));
        drag.Cancel();

        Assert.Equal(0, drag.Offset);
        Assert.Equal(TaskSwipeDragState.Undecided, drag.Move(100, 100, TaskSwipeDirections.From(All)));
        Assert.Equal(TaskSwipeAction.None, drag.Release(TaskSwipeDirections.From(All)));
    }

    [Fact]
    public async Task SwipeLeft_HidesTheCardAndOffersUndo()
    {
        await PublishAsync("Anna");
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);

        await _feed.Cards[0].SwipeLeftCommand.ExecuteAsync(null);

        Assert.Empty(_feed.Cards);
        Assert.True(_feed.IsUndoVisible);
        Assert.Equal(string.Format(AppResources.TasksUndoDismissedFormat, "Anna"), _feed.UndoText);
    }

    [Fact]
    public async Task Undo_AfterSwipeLeft_ShowsTheCardAgain()
    {
        var card = await PublishAsync("Anna");
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);
        await _feed.Cards[0].SwipeLeftCommand.ExecuteAsync(null);

        await _feed.UndoCommand.ExecuteAsync(null);

        Assert.Equal("Anna", Assert.Single(_feed.Cards).Title);
        Assert.False(_feed.IsUndoVisible);
        Assert.Equal(ProactiveCardStatus.Active, (await _cards.GetAsync(card.Id))!.Status);
    }

    [Fact]
    public async Task Undo_AfterSwipeRight_UnparksTheCard()
    {
        var card = await PublishAsync("Quiz", ProactiveCardSecondaryActions.Later);
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);

        await _feed.Cards[0].SwipeRightCommand.ExecuteAsync(null);

        Assert.Empty(_feed.Cards);
        Assert.Equal(ProactiveCardStatus.Parked, (await _cards.GetAsync(card.Id))!.Status);
        Assert.Equal(string.Format(AppResources.TasksUndoLaterFormat, "Quiz"), _feed.UndoText);

        await _feed.UndoCommand.ExecuteAsync(null);

        Assert.Single(_feed.Cards);
        var restored = (await _cards.GetAsync(card.Id))!;
        Assert.Equal(ProactiveCardStatus.Active, restored.Status);
        Assert.Null(restored.ParkedUntilUtc);
    }

    [Fact]
    public async Task Swipe_InADirectionTheCardDoesNotOffer_ChangesNothing()
    {
        var card = await PublishAsync("Quiz", ProactiveCardSecondaryActions.Later);
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);

        await _feed.Cards[0].SwipeLeftCommand.ExecuteAsync(null);

        Assert.Single(_feed.Cards);
        Assert.False(_feed.IsUndoVisible);
        Assert.Equal(ProactiveCardStatus.Active, (await _cards.GetAsync(card.Id))!.Status);
    }

    [Fact]
    public async Task UndoBar_DisappearsAfterItsTime()
    {
        await PublishAsync("Anna");
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);
        await _feed.Cards[0].SwipeLeftCommand.ExecuteAsync(null);

        _time.Advance(CardFeedViewModel.UndoDuration - TimeSpan.FromSeconds(1));
        Assert.True(_feed.IsUndoVisible);

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(_feed.IsUndoVisible);
        Assert.Empty(_feed.Cards);
    }

    [Fact]
    public async Task SecondSwipe_ReplacesTheUndoAndTheEarlierTimerDoesNotHideIt()
    {
        await PublishAsync("Anna");
        _time.Advance(TimeSpan.FromMinutes(1));
        await PublishAsync("Ben");
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);

        await _feed.Cards[0].SwipeLeftCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(5));
        await _feed.Cards[0].SwipeRightCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(3));

        Assert.True(_feed.IsUndoVisible);
        await _feed.UndoCommand.ExecuteAsync(null);
        Assert.Equal("Ben", Assert.Single(_feed.Cards).Title);
    }

    [Fact]
    public async Task Restore_DoesNotReviveACompletedCard()
    {
        var card = await PublishAsync("Anna");
        await _cards.CompleteAsync(card.Id);

        Assert.False(await _cards.RestoreAsync(card.Id));
        Assert.Equal(ProactiveCardStatus.Completed, (await _cards.GetAsync(card.Id))!.Status);
    }

    [Fact]
    public async Task LeavingThePage_HidesTheUndoBar()
    {
        await PublishAsync("Anna");
        _feed.Activate();
        await _feed.LoadCommand.ExecuteAsync(null);
        await _feed.Cards[0].SwipeLeftCommand.ExecuteAsync(null);

        _feed.DismissUndo();

        Assert.False(_feed.IsUndoVisible);
    }

    private Task<ProactiveCard> PublishAsync(string title, ProactiveCardSecondaryActions secondary = All) =>
        _cards.PublishAsync(new ProactiveCard
        {
            CardType = ProactiveCardType.General,
            Title = title,
            ShortText = $"Text zu {title}",
            SecondaryActions = secondary
        });
}
