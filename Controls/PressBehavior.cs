using System.Windows.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// Gives any view of the start page a tap for its main action and a long press for its context menu (issue #29),
/// with the same timing and movement tolerance as the interactive widget cards. The interaction mode of the start page
/// (issue #76) is read from its <see cref="DashboardResourceKeys.InteractionMode"/> resource: in the button-only mode a long
/// press runs the tap action instead of the menu.
/// </summary>
public sealed class PressBehavior : Behavior<View>
{
    /// <summary>Identifies the <see cref="Command"/> property.</summary>
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(PressBehavior));

    /// <summary>Identifies the <see cref="LongPressCommand"/> property.</summary>
    public static readonly BindableProperty LongPressCommandProperty =
        BindableProperty.Create(nameof(LongPressCommand), typeof(ICommand), typeof(PressBehavior), propertyChanged: OnLongPressCommandChanged);

    private static readonly BindableProperty HostInteractionModeProperty =
        BindableProperty.CreateAttached("HostInteractionMode", typeof(InteractionMode), typeof(PressBehavior), InteractionMode.Both, propertyChanged: OnHostInteractionModeChanged);

    private readonly TapGestureRecognizer _tap = new();
    private readonly PointerGestureRecognizer _pointer = new();
    private WidgetInteractionState? _state;
    private AccessibilityActionBinding? _menuAction;
    private ICommand? _observedLongPress;
    private View? _view;

    /// <summary>Gets or sets the main action, run on a tap.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the action run on a long press, usually opening the anchored menu.</summary>
    public ICommand? LongPressCommand
    {
        get => (ICommand?)GetValue(LongPressCommandProperty);
        set => SetValue(LongPressCommandProperty, value);
    }

    /// <inheritdoc />
    protected override void OnAttachedTo(View bindable)
    {
        base.OnAttachedTo(bindable);
        _view = bindable;
        _state = new WidgetInteractionState(TimeProvider.System, action => bindable.Dispatcher.Dispatch(action))
        {
            HasSecondaryActions = LongPressCommand is not null
        };
        _state.LongPressed += OnLongPressed;
        _state.Mode = (InteractionMode)bindable.GetValue(HostInteractionModeProperty);
        bindable.SetDynamicResource(HostInteractionModeProperty, DashboardResourceKeys.InteractionMode);

        // Screen readers reach the menu in every mode, even where there is no three-dot button.
        _menuAction = new AccessibilityActionBinding(
            bindable,
            AppResources.WidgetOpenActionsAction,
            () => LongPressCommand?.CanExecute(null) == true,
            () => Execute(LongPressCommand));
        ObserveLongPress(LongPressCommand);

        _tap.Tapped += OnTapped;
        _pointer.PointerPressed += OnPointerPressed;
        _pointer.PointerMoved += OnPointerMoved;
        _pointer.PointerReleased += OnPointerReleased;
        _pointer.PointerExited += OnPointerReleased;
        bindable.GestureRecognizers.Add(_tap);
        bindable.GestureRecognizers.Add(_pointer);

        // Behaviors do not inherit the binding context, so it follows the view explicitly.
        BindingContext = bindable.BindingContext;
        bindable.BindingContextChanged += OnViewBindingContextChanged;
    }

    /// <inheritdoc />
    protected override void OnDetachingFrom(View bindable)
    {
        bindable.RemoveDynamicResource(HostInteractionModeProperty);
        ObserveLongPress(null);
        _menuAction?.Dispose();
        _menuAction = null;
        bindable.BindingContextChanged -= OnViewBindingContextChanged;
        bindable.GestureRecognizers.Remove(_tap);
        bindable.GestureRecognizers.Remove(_pointer);
        _tap.Tapped -= OnTapped;
        _pointer.PointerPressed -= OnPointerPressed;
        _pointer.PointerMoved -= OnPointerMoved;
        _pointer.PointerReleased -= OnPointerReleased;
        _pointer.PointerExited -= OnPointerReleased;

        if (_state is not null)
        {
            _state.LongPressed -= OnLongPressed;
            _state.Dispose();
            _state = null;
        }

        _view = null;
        base.OnDetachingFrom(bindable);
    }

    private static void OnLongPressCommandChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var behavior = (PressBehavior)bindable;
        if (behavior._state is { } state)
        {
            state.HasSecondaryActions = newValue is not null;
            behavior.ObserveLongPress((ICommand?)newValue);
            behavior._menuAction?.Refresh();
        }
    }

    private void ObserveLongPress(ICommand? command)
    {
        if (ReferenceEquals(_observedLongPress, command))
        {
            return;
        }

        if (_observedLongPress is not null)
        {
            _observedLongPress.CanExecuteChanged -= OnLongPressCanExecuteChanged;
        }

        _observedLongPress = command;
        if (_observedLongPress is not null)
        {
            _observedLongPress.CanExecuteChanged += OnLongPressCanExecuteChanged;
        }
    }

    private void OnLongPressCanExecuteChanged(object? sender, EventArgs e) => _menuAction?.Refresh();

    private static void OnHostInteractionModeChanged(BindableObject bindable, object oldValue, object newValue)
    {
        foreach (var behavior in ((View)bindable).Behaviors.OfType<PressBehavior>())
        {
            if (behavior._state is { } state)
            {
                state.Mode = (InteractionMode)newValue;
            }
        }
    }

    private void OnViewBindingContextChanged(object? sender, EventArgs e) => BindingContext = _view?.BindingContext;

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (_state?.TryTakeTap() == true)
        {
            Execute(Command);
        }
    }

    private void OnLongPressed(object? sender, EventArgs e) => Execute(_state?.LongPressTarget(Command, LongPressCommand));

    private void OnPointerPressed(object? sender, PointerEventArgs e)
    {
        var position = e.GetPosition(_view) ?? Point.Zero;
        _state?.Press(position.X, position.Y);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.GetPosition(_view) is { } position)
        {
            _state?.Move(position.X, position.Y);
        }
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e) => _state?.Release();

    private static bool Execute(ICommand? command)
    {
        if (command?.CanExecute(null) != true)
        {
            return false;
        }

        command.Execute(null);
        return true;
    }
}
