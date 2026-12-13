using System.ComponentModel;
using System.Windows.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Theming;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// Card of every interactive widget and tile, following the unified interaction pattern of issues #24 and #25:
/// a tap runs <see cref="PrimaryCommand"/>, a long press or the small round three-dot button bottom right runs
/// <see cref="SecondaryCommand"/>, and with <see cref="PreviousCommand"/> or <see cref="NextCommand"/> swipes
/// navigate, while semi-transparent edge arrows appear only during the interaction. The interaction mode of the start page
/// (issue #76) decides whether the three-dot button is shown and whether a long press opens the menu or counts as a tap.
/// </summary>
/// <remarks>The rules live in the MAUI-free <see cref="WidgetInteractionState"/>.</remarks>
[ContentProperty(nameof(CardContent))]
public partial class InteractiveWidgetCard : ContentView
{
    /// <summary>Identifies the <see cref="CardContent"/> property.</summary>
    public static readonly BindableProperty CardContentProperty =
        BindableProperty.Create(nameof(CardContent), typeof(View), typeof(InteractiveWidgetCard), propertyChanged: OnCardContentChanged);

    /// <summary>Identifies the <see cref="PrimaryCommand"/> property.</summary>
    public static readonly BindableProperty PrimaryCommandProperty =
        BindableProperty.Create(nameof(PrimaryCommand), typeof(ICommand), typeof(InteractiveWidgetCard));

    /// <summary>Identifies the <see cref="SecondaryCommand"/> property.</summary>
    public static readonly BindableProperty SecondaryCommandProperty =
        BindableProperty.Create(nameof(SecondaryCommand), typeof(ICommand), typeof(InteractiveWidgetCard), propertyChanged: OnCommandsChanged);

    /// <summary>Identifies the <see cref="PreviousCommand"/> property.</summary>
    public static readonly BindableProperty PreviousCommandProperty =
        BindableProperty.Create(nameof(PreviousCommand), typeof(ICommand), typeof(InteractiveWidgetCard), propertyChanged: OnCommandsChanged);

    /// <summary>Identifies the <see cref="NextCommand"/> property.</summary>
    public static readonly BindableProperty NextCommandProperty =
        BindableProperty.Create(nameof(NextCommand), typeof(ICommand), typeof(InteractiveWidgetCard), propertyChanged: OnCommandsChanged);

    /// <summary>Identifies the <see cref="InteractionMode"/> property.</summary>
    public static readonly BindableProperty InteractionModeProperty =
        BindableProperty.Create(nameof(InteractionMode), typeof(InteractionMode), typeof(InteractiveWidgetCard), InteractionMode.Both,
            propertyChanged: (bindable, _, value) => ((InteractiveWidgetCard)bindable)._state.Mode = (InteractionMode)value);

    /// <summary>Identifies the <see cref="Description"/> property.</summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(nameof(Description), typeof(string), typeof(InteractiveWidgetCard), AppResources.WidgetDefaultDescription,
            propertyChanged: (bindable, _, value) => SemanticProperties.SetDescription(((InteractiveWidgetCard)bindable).Card, (string?)value));

    /// <summary>Identifies the <see cref="Hint"/> property.</summary>
    public static readonly BindableProperty HintProperty =
        BindableProperty.Create(nameof(Hint), typeof(string), typeof(InteractiveWidgetCard),
            propertyChanged: (bindable, _, value) => SemanticProperties.SetHint(((InteractiveWidgetCard)bindable).Card, (string?)value));

    /// <summary>Identifies the <see cref="PreviousDescription"/> property.</summary>
    public static readonly BindableProperty PreviousDescriptionProperty =
        BindableProperty.Create(nameof(PreviousDescription), typeof(string), typeof(InteractiveWidgetCard), AppResources.WidgetPreviousDescription,
            propertyChanged: (bindable, _, value) => SemanticProperties.SetDescription(((InteractiveWidgetCard)bindable).PreviousArrow, (string?)value));

    /// <summary>Identifies the <see cref="NextDescription"/> property.</summary>
    public static readonly BindableProperty NextDescriptionProperty =
        BindableProperty.Create(nameof(NextDescription), typeof(string), typeof(InteractiveWidgetCard), AppResources.WidgetNextDescription,
            propertyChanged: (bindable, _, value) => SemanticProperties.SetDescription(((InteractiveWidgetCard)bindable).NextArrow, (string?)value));

    /// <summary>Identifies the <see cref="IsTaskRow"/> property.</summary>
    public static readonly BindableProperty IsTaskRowProperty =
        BindableProperty.Create(nameof(IsTaskRow), typeof(bool), typeof(InteractiveWidgetCard), false,
            propertyChanged: (bindable, _, _) => ((InteractiveWidgetCard)bindable).ApplyTaskRow());

    private readonly WidgetInteractionState _state;
    private AccessibilityActionBinding? _menuAction;
    private ICommand? _observedPrevious;
    private ICommand? _observedNext;

    /// <summary>
    /// Initializes a new instance of the <see cref="InteractiveWidgetCard"/> class.
    /// </summary>
    public InteractiveWidgetCard()
    {
        InitializeComponent();
        _state = new WidgetInteractionState(TimeProvider.System, action => Dispatcher.Dispatch(action));
        _state.PropertyChanged += OnStateChanged;
        _state.LongPressed += (_, _) => Execute(_state.LongPressTarget(PrimaryCommand, SecondaryCommand));
        SetDynamicResource(InteractionModeProperty, DashboardResourceKeys.InteractionMode);
        _menuAction = new AccessibilityActionBinding(
            Card,
            AppResources.WidgetOpenActionsAction,
            () => SecondaryCommand?.CanExecute(null) == true,
            () => Execute(SecondaryCommand));
        Unloaded += (_, _) => _state.Dispose();
    }

    /// <summary>
    /// Gets or sets whether the card is a row of the task list (issue #87): without frame, corners or shadow and filled
    /// with the bottom color of the elephant landscape instead of the card surface.
    /// </summary>
    public bool IsTaskRow
    {
        get => (bool)GetValue(IsTaskRowProperty);
        set => SetValue(IsTaskRowProperty, value);
    }

    /// <summary>Gets or sets the content shown inside the card.</summary>
    public View? CardContent
    {
        get => (View?)GetValue(CardContentProperty);
        set => SetValue(CardContentProperty, value);
    }

    /// <summary>Gets or sets how the secondary actions are opened; follows the start page unless set.</summary>
    public InteractionMode InteractionMode
    {
        get => (InteractionMode)GetValue(InteractionModeProperty);
        set => SetValue(InteractionModeProperty, value);
    }

    /// <summary>Gets or sets the main action, run on tap.</summary>
    public ICommand? PrimaryCommand
    {
        get => (ICommand?)GetValue(PrimaryCommandProperty);
        set => SetValue(PrimaryCommandProperty, value);
    }

    /// <summary>Gets or sets the secondary actions menu, run on long press or with the three-dot button; none hides the button.</summary>
    public ICommand? SecondaryCommand
    {
        get => (ICommand?)GetValue(SecondaryCommandProperty);
        set => SetValue(SecondaryCommandProperty, value);
    }

    /// <summary>Gets or sets the navigation to the previous item, e.g. the day before; enables swipes and arrows.</summary>
    public ICommand? PreviousCommand
    {
        get => (ICommand?)GetValue(PreviousCommandProperty);
        set => SetValue(PreviousCommandProperty, value);
    }

    /// <summary>Gets or sets the navigation to the next item, e.g. the day after; enables swipes and arrows.</summary>
    public ICommand? NextCommand
    {
        get => (ICommand?)GetValue(NextCommandProperty);
        set => SetValue(NextCommandProperty, value);
    }

    /// <summary>Gets or sets the accessible name of the card, read by screen readers.</summary>
    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets the accessible hint of the card, e.g. what a tap does.</summary>
    public string? Hint
    {
        get => (string?)GetValue(HintProperty);
        set => SetValue(HintProperty, value);
    }

    /// <summary>Gets or sets the accessible name of the left arrow.</summary>
    public string PreviousDescription
    {
        get => (string)GetValue(PreviousDescriptionProperty);
        set => SetValue(PreviousDescriptionProperty, value);
    }

    /// <summary>Gets or sets the accessible name of the right arrow.</summary>
    public string NextDescription
    {
        get => (string)GetValue(NextDescriptionProperty);
        set => SetValue(NextDescriptionProperty, value);
    }

    private void ApplyTaskRow()
    {
        if (!IsTaskRow)
        {
            return;
        }

        Card.StrokeThickness = 0;
        Card.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 0 };
        Card.Shadow = null!;
        Card.SetDynamicResource(Border.BackgroundColorProperty, SceneGroundColorKeys.Ground);
    }

    private static void OnCardContentChanged(BindableObject bindable, object oldValue, object newValue)
    {
        var card = (InteractiveWidgetCard)bindable;
        var content = newValue as View;
        if (content is not null && card.IsAncestorOfBody(content))
        {
            // Placing an ancestor inside Body creates a parent cycle that hangs the UI thread instead of failing.
            throw new InvalidOperationException("The card content must not contain the card's own template.");
        }

        card.Body.Content = content;
    }

    private bool IsAncestorOfBody(Element candidate)
    {
        for (Element? element = Body; element is not null && !ReferenceEquals(element, this); element = element.Parent)
        {
            if (ReferenceEquals(element, candidate))
            {
                return true;
            }
        }

        return false;
    }

    private static void OnCommandsChanged(BindableObject bindable, object oldValue, object newValue) =>
        ((InteractiveWidgetCard)bindable).UpdateCommands();

    private void UpdateCommands()
    {
        _state.HasSecondaryActions = SecondaryCommand is not null;
        _menuAction?.Refresh();
        _state.SupportsNavigation = PreviousCommand is not null || NextCommand is not null;

        Observe(ref _observedPrevious, PreviousCommand);
        Observe(ref _observedNext, NextCommand);
        UpdateCanNavigate();
    }

    private void Observe(ref ICommand? observed, ICommand? command)
    {
        if (ReferenceEquals(observed, command))
        {
            return;
        }

        if (observed is not null)
        {
            observed.CanExecuteChanged -= OnCanNavigateChanged;
        }

        observed = command;
        if (observed is not null)
        {
            observed.CanExecuteChanged += OnCanNavigateChanged;
        }
    }

    private void OnCanNavigateChanged(object? sender, EventArgs e) => UpdateCanNavigate();

    private void UpdateCanNavigate()
    {
        _state.CanGoPrevious = PreviousCommand?.CanExecute(null) == true;
        _state.CanGoNext = NextCommand?.CanExecute(null) == true;
    }

    private void OnStateChanged(object? sender, PropertyChangedEventArgs e)
    {
        PreviousArrow.IsVisible = _state.IsPreviousArrowVisible;
        NextArrow.IsVisible = _state.IsNextArrowVisible;
        OverlayButton.IsVisible = _state.IsOverlayButtonVisible;
        OverlaySpacer.IsVisible = _state.IsOverlayButtonVisible;
    }

    private async void OnCardTapped(object? sender, TappedEventArgs e)
    {
        if (!_state.TryTakeTap() || PrimaryCommand is not { } command || !command.CanExecute(null))
        {
            return;
        }

        // Short fade as tap feedback; Border has no pressed state.
        await Card.FadeToAsync(0.6, 60);
        await Card.FadeToAsync(1, 120);
        command.Execute(null);
    }

    private void OnPointerPressed(object? sender, PointerEventArgs e)
    {
        var position = e.GetPosition(Card) ?? Point.Zero;
        _state.Press(position.X, position.Y);
    }

    private void OnPointerMoved(object? sender, PointerEventArgs e)
    {
        if (e.GetPosition(Card) is { } position)
        {
            _state.Move(position.X, position.Y);
        }
    }

    private void OnPointerReleased(object? sender, PointerEventArgs e) => _state.Release();

    private void OnSwipedLeft(object? sender, SwipedEventArgs e) => Navigate(NextCommand);

    private void OnSwipedRight(object? sender, SwipedEventArgs e) => Navigate(PreviousCommand);

    private void OnPreviousClicked(object? sender, EventArgs e) => Navigate(PreviousCommand);

    private void OnNextClicked(object? sender, EventArgs e) => Navigate(NextCommand);

    private void OnOverlayTapped(object? sender, TappedEventArgs e) => Execute(SecondaryCommand);

    private void Navigate(ICommand? command)
    {
        _state.Navigated();
        Execute(command);
    }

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
