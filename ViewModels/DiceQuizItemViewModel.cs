using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.ViewModels;

/// <summary>One remembered item of the "Durchgerüttelt" as shown on the table (issue #35).</summary>
public sealed class DiceQuizItemViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizItemViewModel"/> class.
    /// </summary>
    public DiceQuizItemViewModel(DiceQuizItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        Item = item;
    }

    /// <summary>Gets the item.</summary>
    public DiceQuizItem Item { get; }

    /// <summary>Gets the German name.</summary>
    public string Name => Item.Name;

    /// <summary>Gets the face of a die, otherwise 0.</summary>
    public int Pips => Item.Mode == DiceQuizMode.Dice ? Item.Value : 0;

    /// <summary>Gets the swatch color, or <c>null</c>.</summary>
    public string? ColorHex => Item.ColorHex;

    /// <summary>Gets the big picture or text in the middle of the tile: a symbol, a digit or a word.</summary>
    public string CenterText => Item.Mode switch
    {
        DiceQuizMode.Symbols => Item.Glyph ?? Item.Name,
        DiceQuizMode.Numbers or DiceQuizMode.Words => Item.Name,
        _ => string.Empty
    };

    /// <summary>Gets a value indicating whether the name is shown below the tile.</summary>
    public bool ShowsName => Item.Mode is DiceQuizMode.Symbols or DiceQuizMode.Colors;
}

/// <summary>One stimulus mode on the briefing (issue #35).</summary>
public sealed partial class DiceQuizModeOptionViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizModeOptionViewModel"/> class.
    /// </summary>
    public DiceQuizModeOptionViewModel(DiceQuizMode mode, string title, Action<DiceQuizModeOptionViewModel> choose)
    {
        ArgumentNullException.ThrowIfNull(choose);
        Mode = mode;
        Title = title;
        ChooseCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(() => choose(this));
    }

    /// <summary>Gets the command choosing the mode.</summary>
    public System.Windows.Input.ICommand ChooseCommand { get; }

    /// <summary>Gets the mode.</summary>
    public DiceQuizMode Mode { get; }

    /// <summary>Gets the German title.</summary>
    public string Title { get; }
}

/// <summary>One answer button of an intermediate or the core question (issue #35).</summary>
public sealed class DiceQuizOptionViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DiceQuizOptionViewModel"/> class.
    /// </summary>
    public DiceQuizOptionViewModel(string text, Func<string, Task> choose)
    {
        ArgumentNullException.ThrowIfNull(choose);
        Text = text;
        ChooseCommand = new CommunityToolkit.Mvvm.Input.AsyncRelayCommand(() => choose(text));
    }

    /// <summary>Gets the answer text.</summary>
    public string Text { get; }

    /// <summary>Gets the command choosing the answer.</summary>
    public System.Windows.Input.ICommand ChooseCommand { get; }
}
