namespace Erinnerfant.Controls;

/// <summary>
/// The shared header of every game (issue #36), shown as the <c>Shell.TitleView</c>: the game name on the left and the
/// active player on the right. Tapping the player asks "Wer spielt?" again. Its binding context is the
/// <see cref="ViewModels.PlayerBarViewModel"/> of the game.
/// </summary>
public partial class GameHeaderView : ContentView
{
    /// <summary>Identifies the <see cref="GameName"/> property.</summary>
    public static readonly BindableProperty GameNameProperty =
        BindableProperty.Create(nameof(GameName), typeof(string), typeof(GameHeaderView), string.Empty, propertyChanged: OnGameNameChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="GameHeaderView"/> class.
    /// </summary>
    public GameHeaderView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the name of the game shown on the left.</summary>
    public string GameName
    {
        get => (string)GetValue(GameNameProperty);
        set => SetValue(GameNameProperty, value);
    }

    private static void OnGameNameChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((GameHeaderView)bindable).GameNameLabel.Text = newValue as string ?? string.Empty;
}
