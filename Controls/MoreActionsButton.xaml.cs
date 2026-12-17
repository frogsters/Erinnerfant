using System.Windows.Input;
using Erinnerfant.Models;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Controls;

/// <summary>
/// The shared three-dot button that opens the secondary actions of a start page widget, contact or place. It looks
/// like the button of the interactive widget cards everywhere. Whether it is shown follows the
/// <see cref="DashboardResourceKeys.InteractionMode"/> resource of the start page (issue #76): hidden in the
/// long-press-only mode; in the button-only mode a button with <see cref="IsSeparate"/> replaces the one on the content that
/// declares <see cref="HasSeparateTwin"/>, while every other button stays the visible way to its menu.
/// </summary>
public partial class MoreActionsButton : ContentView
{
    /// <summary>Identifies the <see cref="Command"/> property.</summary>
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(MoreActionsButton));

    /// <summary>Identifies the <see cref="Description"/> property.</summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(nameof(Description), typeof(string), typeof(MoreActionsButton), propertyChanged: OnDescriptionChanged);

    /// <summary>Identifies the <see cref="InteractionMode"/> property.</summary>
    public static readonly BindableProperty InteractionModeProperty =
        BindableProperty.Create(nameof(InteractionMode), typeof(InteractionMode), typeof(MoreActionsButton), InteractionMode.Both,
            propertyChanged: (bindable, _, _) => ((MoreActionsButton)bindable).UpdateTouchAreaVisibility());

    /// <summary>Identifies the <see cref="IsSeparate"/> property.</summary>
    public static readonly BindableProperty IsSeparateProperty =
        BindableProperty.Create(nameof(IsSeparate), typeof(bool), typeof(MoreActionsButton), false,
            propertyChanged: (bindable, _, _) => ((MoreActionsButton)bindable).UpdateTouchAreaVisibility());

    /// <summary>Identifies the <see cref="HasSeparateTwin"/> property.</summary>
    public static readonly BindableProperty HasSeparateTwinProperty =
        BindableProperty.Create(nameof(HasSeparateTwin), typeof(bool), typeof(MoreActionsButton), false,
            propertyChanged: (bindable, _, _) => ((MoreActionsButton)bindable).UpdateTouchAreaVisibility());

    /// <summary>
    /// Initializes a new instance of the <see cref="MoreActionsButton"/> class.
    /// </summary>
    public MoreActionsButton()
    {
        InitializeComponent();
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        TouchArea.GestureRecognizers.Add(tap);
        SetDynamicResource(InteractionModeProperty, DashboardResourceKeys.InteractionMode);
    }

    /// <summary>Occurs when the button is tapped.</summary>
    public event EventHandler<TappedEventArgs>? Tapped;

    /// <summary>Gets or sets the command run on a tap.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the text screen readers announce for the button.</summary>
    public string? Description
    {
        get => (string?)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    /// <summary>Gets or sets how the actions are opened; follows the start page unless set.</summary>
    public InteractionMode InteractionMode
    {
        get => (InteractionMode)GetValue(InteractionModeProperty);
        set => SetValue(InteractionModeProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this is the button that sits apart from the content (e.g. beneath the name of a
    /// contact) instead of the one on the content; exactly one of the two is shown, and only the apart one in the button-only mode.
    /// </summary>
    public bool IsSeparate
    {
        get => (bool)GetValue(IsSeparateProperty);
        set => SetValue(IsSeparateProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this button on the content has a twin with <see cref="IsSeparate"/> that
    /// replaces it in the button-only mode.
    /// </summary>
    public bool HasSeparateTwin
    {
        get => (bool)GetValue(HasSeparateTwinProperty);
        set => SetValue(HasSeparateTwinProperty, value);
    }

    private static void OnDescriptionChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        SemanticProperties.SetDescription(((MoreActionsButton)bindable).TouchArea, (string?)newValue);

    private void UpdateTouchAreaVisibility() =>
        TouchArea.IsVisible = InteractionModePolicy.ShowsMoreButton(InteractionMode, IsSeparate, HasSeparateTwin);

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (Command?.CanExecute(null) == true)
        {
            Command.Execute(null);
        }

        Tapped?.Invoke(this, e);
    }
}
