using System.Windows.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Navigation;

#if ANDROID
using Android.Views;
using MauiView = Microsoft.Maui.Controls.View;
#endif

namespace Erinnerfant.Controls;

/// <summary>
/// Lets a task card of the tasks page be swiped (issue #152): to the left for <see cref="SwipeLeftCommand"/>, to the
/// right for <see cref="SwipeRightCommand"/>. The rules live in <see cref="TaskSwipeTracker"/>. On Android the touches
/// are read from the native view, because the page's scroll view takes them over once it scrolls; elsewhere the pointer
/// events of the view are used. Taps and long presses keep working through the card's own <see cref="PressBehavior"/>.
/// </summary>
public sealed class TaskSwipeBehavior : Behavior<MauiView>
{
    /// <summary>Identifies the <see cref="SwipeLeftCommand"/> property.</summary>
    public static readonly BindableProperty SwipeLeftCommandProperty =
        BindableProperty.Create(nameof(SwipeLeftCommand), typeof(ICommand), typeof(TaskSwipeBehavior));

    /// <summary>Identifies the <see cref="SwipeRightCommand"/> property.</summary>
    public static readonly BindableProperty SwipeRightCommandProperty =
        BindableProperty.Create(nameof(SwipeRightCommand), typeof(ICommand), typeof(TaskSwipeBehavior));

    /// <summary>Identifies the <see cref="OfferedActions"/> property.</summary>
    public static readonly BindableProperty OfferedActionsProperty =
        BindableProperty.Create(nameof(OfferedActions), typeof(ProactiveCardSecondaryActions), typeof(TaskSwipeBehavior), ProactiveCardSecondaryActions.None);

    private readonly TaskSwipeTracker _tracker = new();
    private readonly PointerGestureRecognizer _pointer = new();
    private MauiView? _view;

    /// <summary>Gets or sets the command run after a swipe to the left.</summary>
    public ICommand? SwipeLeftCommand
    {
        get => (ICommand?)GetValue(SwipeLeftCommandProperty);
        set => SetValue(SwipeLeftCommandProperty, value);
    }

    /// <summary>Gets or sets the command run after a swipe to the right.</summary>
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
    protected override void OnAttachedTo(MauiView bindable)
    {
        base.OnAttachedTo(bindable);
        _view = bindable;
        BindingContext = bindable.BindingContext;
        bindable.BindingContextChanged += OnBindingContextChanged;
#if ANDROID
        bindable.HandlerChanged += OnHandlerChanged;
        bindable.HandlerChanging += OnHandlerChanging;
        AttachNative(bindable.Handler?.PlatformView as Android.Views.View);
#else
        _pointer.PointerPressed += OnPointerPressed;
        _pointer.PointerMoved += OnPointerMoved;
        _pointer.PointerReleased += OnPointerReleased;
        _pointer.PointerExited += OnPointerExited;
        bindable.GestureRecognizers.Add(_pointer);
#endif
    }

    /// <inheritdoc />
    protected override void OnDetachingFrom(MauiView bindable)
    {
        bindable.BindingContextChanged -= OnBindingContextChanged;
#if ANDROID
        bindable.HandlerChanged -= OnHandlerChanged;
        bindable.HandlerChanging -= OnHandlerChanging;
        AttachNative(null);
#else
        bindable.GestureRecognizers.Remove(_pointer);
        _pointer.PointerPressed -= OnPointerPressed;
        _pointer.PointerMoved -= OnPointerMoved;
        _pointer.PointerReleased -= OnPointerReleased;
        _pointer.PointerExited -= OnPointerExited;
#endif
        _view = null;
        base.OnDetachingFrom(bindable);
    }

    private void OnBindingContextChanged(object? sender, EventArgs e) => BindingContext = _view?.BindingContext;

    private void Complete(TaskSwipeAction action)
    {
        var command = action switch
        {
            TaskSwipeAction.Dismiss => SwipeLeftCommand,
            TaskSwipeAction.Later => SwipeRightCommand,
            _ => null
        };
        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }

    private void OnPointerPressed(object? sender, PointerEventArgs e)
    {
        var p = e.GetPosition(_view) ?? Point.Zero;
        _tracker.Press(p.X, p.Y, e.GetPosition(null)?.X);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.GetPosition(_view) is { } p)
        {
            _tracker.Move(p.X, p.Y);
        }
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e)
    {
        var p = e.GetPosition(_view) ?? Point.Zero;
        Complete(_tracker.Release(p.X, p.Y, OfferedActions));
    }

    private void OnPointerExited(object? sender, PointerEventArgs e) => _tracker.Cancel();

#if ANDROID
    private Android.Views.View? _native;

    private void OnHandlerChanged(object? sender, EventArgs e) => AttachNative(_view?.Handler?.PlatformView as Android.Views.View);

    private void OnHandlerChanging(object? sender, HandlerChangingEventArgs e) => AttachNative(null);

    private void AttachNative(Android.Views.View? native)
    {
        if (ReferenceEquals(native, _native))
        {
            return;
        }

        if (_native is not null)
        {
            _native.Touch -= OnNativeTouch;
        }

        _native = native;
        if (_native is not null)
        {
            _native.Touch += OnNativeTouch;
        }
    }

    private void OnNativeTouch(object? sender, Android.Views.View.TouchEventArgs e)
    {
        // Never handled here: taps, long presses and scrolling still receive every touch.
        e.Handled = false;
        if (e.Event is not { } touch || sender is not Android.Views.View native)
        {
            return;
        }

        var density = native.Resources?.DisplayMetrics?.Density ?? 1f;
        if (density <= 0)
        {
            density = 1f;
        }

        var x = touch.GetX() / density;
        var y = touch.GetY() / density;
        switch (touch.ActionMasked)
        {
            case MotionEventActions.Down:
                _tracker.Press(x, y, touch.RawX / density);
                break;
            case MotionEventActions.Move:
                _tracker.Move(x, y);
                break;
            case MotionEventActions.Up:
                Complete(_tracker.Release(x, y, OfferedActions));
                break;
            case MotionEventActions.Cancel:
            case MotionEventActions.PointerDown:
                _tracker.Cancel();
                break;
        }
    }
#endif
}
