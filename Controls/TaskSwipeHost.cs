using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Navigation;

namespace Erinnerfant.Controls;

/// <summary>
/// Host of a task card that lets the card follow the finger sideways (issue #152): to the left for
/// <see cref="SwipeLeftCommand"/> ("Ausblenden"), to the right for <see cref="SwipeRightCommand"/> ("Später erinnern").
/// The card is <see cref="CardContent"/>; <see cref="DismissBackground"/> and <see cref="LaterBackground"/> lie behind it
/// and show while the card moves left or right. The rules live in <see cref="TaskSwipeDrag"/>.
/// </summary>
/// <remarks>
/// On Android the touches are observed in the native dispatch of this host, which sees every touch before its children.
/// A touch listener on the card itself never fired in Build 71, because the children of a view group receive the touch
/// and the group only gets it when no child takes it.
/// </remarks>
public sealed class TaskSwipeHost : ContentView
{
    /// <summary>Identifies the <see cref="CardContent"/> property.</summary>
    public static readonly BindableProperty CardContentProperty =
        BindableProperty.Create(nameof(CardContent), typeof(View), typeof(TaskSwipeHost));

    /// <summary>Identifies the <see cref="DismissBackground"/> property.</summary>
    public static readonly BindableProperty DismissBackgroundProperty =
        BindableProperty.Create(nameof(DismissBackground), typeof(View), typeof(TaskSwipeHost));

    /// <summary>Identifies the <see cref="LaterBackground"/> property.</summary>
    public static readonly BindableProperty LaterBackgroundProperty =
        BindableProperty.Create(nameof(LaterBackground), typeof(View), typeof(TaskSwipeHost));

    /// <summary>Identifies the <see cref="SwipeLeftCommand"/> property.</summary>
    public static readonly BindableProperty SwipeLeftCommandProperty =
        BindableProperty.Create(nameof(SwipeLeftCommand), typeof(ICommand), typeof(TaskSwipeHost));

    /// <summary>Identifies the <see cref="SwipeRightCommand"/> property.</summary>
    public static readonly BindableProperty SwipeRightCommandProperty =
        BindableProperty.Create(nameof(SwipeRightCommand), typeof(ICommand), typeof(TaskSwipeHost));

    /// <summary>Identifies the <see cref="OfferedActions"/> property.</summary>
    public static readonly BindableProperty OfferedActionsProperty =
        BindableProperty.Create(nameof(OfferedActions), typeof(ProactiveCardSecondaryActions), typeof(TaskSwipeHost), ProactiveCardSecondaryActions.None);

    /// <summary>Identifies the <see cref="DirectionsOverride"/> property.</summary>
    public static readonly BindableProperty DirectionsOverrideProperty =
        BindableProperty.Create(nameof(DirectionsOverride), typeof(HorizontalSwipeDirections?), typeof(TaskSwipeHost));

    /// <summary>Identifies the <see cref="SwipeRightKeepsContent"/> property.</summary>
    public static readonly BindableProperty SwipeRightKeepsContentProperty =
        BindableProperty.Create(nameof(SwipeRightKeepsContent), typeof(bool), typeof(TaskSwipeHost));

    private const uint SnapBackDuration = 180;
    private const uint FlyOutDuration = 160;
    private static readonly TimeSpan ResetDelay = TimeSpan.FromMilliseconds(400);

    private readonly TaskSwipeDrag _drag = new();
    private readonly Grid _root = new();
    private bool _isAnimating;

    /// <summary>Initializes a new instance of the <see cref="TaskSwipeHost"/> class.</summary>
    public TaskSwipeHost()
    {
        Content = _root;
    }

    /// <summary>Gets or sets the card that follows the finger.</summary>
    public View? CardContent
    {
        get => (View?)GetValue(CardContentProperty);
        set => SetValue(CardContentProperty, value);
    }

    /// <summary>Gets or sets the cue shown behind the card while it moves to the left.</summary>
    public View? DismissBackground
    {
        get => (View?)GetValue(DismissBackgroundProperty);
        set => SetValue(DismissBackgroundProperty, value);
    }

    /// <summary>Gets or sets the cue shown behind the card while it moves to the right.</summary>
    public View? LaterBackground
    {
        get => (View?)GetValue(LaterBackgroundProperty);
        set => SetValue(LaterBackgroundProperty, value);
    }

    /// <summary>Gets the directions this host offers, derived from <see cref="OfferedActions"/> for task cards.</summary>
    private HorizontalSwipeDirections Directions => DirectionsOverride ?? TaskSwipeDirections.From(OfferedActions);

    /// <summary>
    /// Gets or sets the directions offered instead of those of <see cref="OfferedActions"/>; used by list entries, which
    /// offer checking off to the right and deleting to the left (issue #158).
    /// </summary>
    public HorizontalSwipeDirections? DirectionsOverride
    {
        get => (HorizontalSwipeDirections?)GetValue(DirectionsOverrideProperty);
        set => SetValue(DirectionsOverrideProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a completed swipe to the right leaves the content in place and lets it
    /// slide back, e.g. when a list entry is checked off (issue #158); otherwise the content flies out as on task cards.
    /// </summary>
    public bool SwipeRightKeepsContent
    {
        get => (bool)GetValue(SwipeRightKeepsContentProperty);
        set => SetValue(SwipeRightKeepsContentProperty, value);
    }

    /// <summary>Gets or sets the command run after a completed swipe to the left.</summary>
    public ICommand? SwipeLeftCommand
    {
        get => (ICommand?)GetValue(SwipeLeftCommandProperty);
        set => SetValue(SwipeLeftCommandProperty, value);
    }

    /// <summary>Gets or sets the command run after a completed swipe to the right.</summary>
    public ICommand? SwipeRightCommand
    {
        get => (ICommand?)GetValue(SwipeRightCommandProperty);
        set => SetValue(SwipeRightCommandProperty, value);
    }

    /// <summary>Gets or sets the actions the card offers; a swipe only works in a direction whose action is offered.</summary>
    public ProactiveCardSecondaryActions OfferedActions
    {
        get => (ProactiveCardSecondaryActions)GetValue(OfferedActionsProperty);
        set => SetValue(OfferedActionsProperty, value);
    }

    /// <inheritdoc />
    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName is nameof(CardContent) or nameof(DismissBackground) or nameof(LaterBackground))
        {
            Rebuild();
        }
    }

    /// <summary>Raised by the platform observer when a touch starts, in device-independent units.</summary>
    internal void TouchDown(double x, double y, double? screenX)
    {
        if (_isAnimating)
        {
            return;
        }

        _drag.Press(x, y, screenX);
    }

    /// <summary>
    /// Raised by the platform observer when the finger moves. Returns <c>true</c> once the card is dragged, so the
    /// platform keeps the touch away from the scrolling page and from the tap and long press of the card.
    /// </summary>
    internal bool TouchMove(double x, double y)
    {
        if (_isAnimating)
        {
            return false;
        }

        var state = _drag.Move(x, y, Directions);
        if (state == TaskSwipeDragState.Dragging)
        {
            SetOffset(_drag.Offset);
        }

        return state == TaskSwipeDragState.Dragging;
    }

    /// <summary>Raised by the platform observer when the finger is lifted; returns <c>true</c> if the card was dragged.</summary>
    internal bool TouchUp(double x, double y)
    {
        if (_isAnimating)
        {
            return false;
        }

        var wasDragging = _drag.IsDragging;
        if (wasDragging)
        {
            _drag.Move(x, y, Directions);
        }

        var action = _drag.Release(Directions);
        if (action == TaskSwipeAction.None)
        {
            _ = SnapBackAsync();
        }
        else if (action == TaskSwipeAction.Later && SwipeRightKeepsContent)
        {
            RunAndSnapBack(SwipeRightCommand);
        }
        else
        {
            _ = FlyOutAsync(action);
        }

        return wasDragging;
    }

    /// <summary>Raised by the platform observer when the touch is cancelled.</summary>
    internal void TouchCancel()
    {
        if (_isAnimating)
        {
            return;
        }

        _drag.Cancel();
        _ = SnapBackAsync();
    }

    private void Rebuild()
    {
        _root.Children.Clear();
        if (DismissBackground is { } dismiss)
        {
            dismiss.IsVisible = false;
            _root.Add(dismiss);
        }

        if (LaterBackground is { } later)
        {
            later.IsVisible = false;
            _root.Add(later);
        }

        if (CardContent is { } card)
        {
            _root.Add(card);
        }

    }

    private void SetOffset(double offset)
    {
        if (CardContent is { } card)
        {
            card.TranslationX = offset;
        }

        if (DismissBackground is { } dismiss)
        {
            dismiss.IsVisible = offset < 0;
        }

        if (LaterBackground is { } later)
        {
            later.IsVisible = offset > 0;
        }
    }

    private async Task SnapBackAsync()
    {
        if (CardContent is not { } card || card.TranslationX == 0)
        {
            SetOffset(0);
            return;
        }

        _isAnimating = true;
        try
        {
            await card.TranslateToAsync(0, 0, SnapBackDuration, Easing.CubicOut);
        }
        finally
        {
            SetOffset(0);
            _isAnimating = false;
        }
    }

    private void RunAndSnapBack(ICommand? command)
    {
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }

        _ = SnapBackAsync();
    }

    private async Task FlyOutAsync(TaskSwipeAction action)
    {
        var command = action == TaskSwipeAction.Dismiss ? SwipeLeftCommand : SwipeRightCommand;
        if (CardContent is { } card)
        {
            _isAnimating = true;
            try
            {
                var width = Math.Max(Width, card.Width) + 40;
                await card.TranslateToAsync(action == TaskSwipeAction.Dismiss ? -width : width, 0, FlyOutDuration, Easing.CubicIn);
            }
            finally
            {
                _isAnimating = false;
            }
        }

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }

        // The card left the list; if the action fails or is undone, it comes back in place. The reset waits a moment,
        // so the card does not jump back before the list removes it.
        var commandTask = command is IAsyncRelayCommand asyncCommand ? asyncCommand.ExecutionTask : null;
        if (commandTask is not null)
        {
            await commandTask;
        }

        await Task.Delay(ResetDelay);
        if (CardContent is { } moved)
        {
            moved.TranslationX = 0;
        }

        SetOffset(0);
    }
}
