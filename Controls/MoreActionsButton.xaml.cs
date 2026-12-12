using System.Windows.Input;

namespace Erinnerfant.Controls;

/// <summary>
/// The shared three-dot button that opens the secondary actions of a start page widget, contact or place. It looks
/// like the button of the interactive widget cards everywhere and is hidden in the simple view through the
/// <c>DashboardShowMoreButtons</c> resource of the start page.
/// </summary>
public partial class MoreActionsButton : ContentView
{
    /// <summary>Identifies the <see cref="Command"/> property.</summary>
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(MoreActionsButton));

    /// <summary>Identifies the <see cref="Description"/> property.</summary>
    public static readonly BindableProperty DescriptionProperty =
        BindableProperty.Create(nameof(Description), typeof(string), typeof(MoreActionsButton), propertyChanged: OnDescriptionChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="MoreActionsButton"/> class.
    /// </summary>
    public MoreActionsButton()
    {
        InitializeComponent();
        var tap = new TapGestureRecognizer();
        tap.Tapped += OnTapped;
        TouchArea.GestureRecognizers.Add(tap);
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

    private static void OnDescriptionChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        SemanticProperties.SetDescription(((MoreActionsButton)bindable).TouchArea, (string?)newValue);

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (Command?.CanExecute(null) == true)
        {
            Command.Execute(null);
        }

        Tapped?.Invoke(this, e);
    }
}
