using System.Windows.Input;

namespace Erinnerfant.Controls;

/// <summary>
/// Large tappable card with an icon, a caption and a chevron, used for the main actions.
/// </summary>
public partial class ActionCard : ContentView
{
    /// <summary>Identifies the <see cref="Text"/> property.</summary>
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(ActionCard), string.Empty);

    /// <summary>Identifies the <see cref="Glyph"/> property.</summary>
    public static readonly BindableProperty GlyphProperty =
        BindableProperty.Create(nameof(Glyph), typeof(string), typeof(ActionCard), string.Empty);

    /// <summary>Identifies the <see cref="Command"/> property.</summary>
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(ActionCard));

    /// <summary>
    /// Initializes a new instance of the <see cref="ActionCard"/> class.
    /// </summary>
    public ActionCard()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the caption.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the icon glyph, see <see cref="Resources.Icons"/>.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    /// <summary>Gets or sets the command executed on tap.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    private async void OnTapped(object? sender, TappedEventArgs e)
    {
        if (Command is not { } command || !command.CanExecute(null))
        {
            return;
        }

        // Short fade as tap feedback; Border has no pressed state.
        await Card.FadeToAsync(0.6, 60);
        await Card.FadeToAsync(1, 120);
        command.Execute(null);
    }
}
