using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One illustrated, colorful tile of the games menu (issues #26, #27): a tap plays at the adaptive level, "Stufe wählen"
/// lets the player choose the level by hand.
/// </summary>
public sealed partial class GameTileViewModel : ObservableObject
{
    private readonly Func<GameTileViewModel, Task> _play;
    private readonly Func<GameTileViewModel, Task> _chooseLevel;

    [ObservableProperty]
    private string? imageFile;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GridRow), nameof(GridColumn))]
    private int gridIndex;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GridRow), nameof(GridColumn), nameof(IsWide), nameof(IsCompact))]
    private int gridColumns = GamesViewModel.DefaultTileColumns;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LevelText), nameof(AccessibleText))]
    private int recommendedLevel = 1;

    [ObservableProperty]
    private int maxSelectableLevel = 1;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PersonalBestText), nameof(HasPersonalBest), nameof(AccessibleText))]
    private QuizHighScore? personalBest;

    /// <summary>
    /// Initializes a new instance of the <see cref="GameTileViewModel"/> class.
    /// </summary>
    /// <param name="quizType">The game.</param>
    /// <param name="title">The name of the game.</param>
    /// <param name="subtitle">One short line on what the game is about.</param>
    /// <param name="play">Starts the game at the adaptive level.</param>
    /// <param name="chooseLevel">Lets the player choose the level.</param>
    public GameTileViewModel(QuizType quizType, string title, string subtitle, Func<GameTileViewModel, Task> play, Func<GameTileViewModel, Task> chooseLevel)
    {
        QuizType = quizType;
        Title = title;
        Subtitle = subtitle;
        _play = play;
        _chooseLevel = chooseLevel;
    }

    /// <summary>Gets the game.</summary>
    public QuizType QuizType { get; }

    /// <summary>Gets the name of the game.</summary>
    public string Title { get; }

    /// <summary>Gets one short line on what the game is about.</summary>
    public string Subtitle { get; }

    /// <summary>Gets the row of the tile in the grid of the games menu.</summary>
    public int GridRow => GridIndex / Math.Max(1, GridColumns);

    /// <summary>Gets the column of the tile in the grid of the games menu.</summary>
    public int GridColumn => GridIndex % Math.Max(1, GridColumns);

    /// <summary>Gets a value indicating whether the tile spans the full width as a compact horizontal row.</summary>
    public bool IsWide => GridColumns == 1;

    /// <summary>Gets a value indicating whether the tile shares its row with another tile.</summary>
    public bool IsCompact => !IsWide;

    /// <summary>Gets the level the adaptive engine suggests.</summary>
    public string LevelText => string.Format(CultureInfo.CurrentCulture, AppResources.GamesRecommendedLevelFormat, RecommendedLevel);

    /// <summary>Gets a value indicating whether a personal best exists.</summary>
    public bool HasPersonalBest => PersonalBest is not null;

    /// <summary>Gets the personal best, or an encouraging line before the first finished round.</summary>
    public string PersonalBestText => PersonalBest is { } best
        ? string.Format(CultureInfo.CurrentCulture, AppResources.GamesPersonalBestFormat, Math.Round(best.BestScore).ToString("0", CultureInfo.CurrentCulture), best.DifficultyLevel)
        : AppResources.GamesNoPersonalBest;

    /// <summary>Gets the text screen readers read for the tile.</summary>
    public string AccessibleText => string.Join(". ", Title, Subtitle, LevelText, PersonalBestText);

    /// <summary>Places the tile in a grid that fills the rows from left to right.</summary>
    /// <param name="index">The position of the tile in the menu.</param>
    /// <param name="columns">The number of tiles per row.</param>
    internal void PlaceInGrid(int index, int columns)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(columns);
        GridIndex = index;
        GridColumns = columns;
    }

    /// <summary>Plays at the adaptive level.</summary>
    [RelayCommand]
    private Task PlayAsync() => _play(this);

    /// <summary>Chooses the level by hand.</summary>
    [RelayCommand]
    private Task ChooseLevelAsync() => _chooseLevel(this);
}
