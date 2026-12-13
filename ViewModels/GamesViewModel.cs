using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The games menu (issues #26, #27, #28): an illustrated tile per game with the adaptive level and the personal best, a manual
/// level choice and a random game. A kept game is offered to continue before a new one replaces it. In the simple view and
/// with high contrast the decorative menu background is hidden (issue #61).
/// </summary>
public sealed partial class GamesViewModel : ViewModelBase
{
    /// <summary>The number of game tiles side by side in one row of the menu for the default text size.</summary>
    public const int DefaultTileColumns = 2;

    private readonly IAdaptiveEngine _adaptive;
    private readonly IScoringEngine _scoring;
    private readonly IGameSessionRepository _sessions;
    private readonly IGameImageStore _images;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ISettingsService _settings;
    private readonly IUiDispatcher _dispatcher;
    private readonly ISystemAccessibilityService _accessibility;
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TileRows))]
    private int tileColumns = DefaultTileColumns;

    [ObservableProperty]
    private string? backgroundFile;

    private bool showDecorations;

    [ObservableProperty]
    private string? surpriseImageFile;

    /// <summary>
    /// Initializes a new instance of the <see cref="GamesViewModel"/> class.
    /// </summary>
    public GamesViewModel(
        IAdaptiveEngine adaptive,
        IScoringEngine scoring,
        IGameSessionRepository sessions,
        IGameImageStore images,
        INavigationService navigation,
        IDialogService dialogs,
        ISettingsService settings,
        IUiDispatcher dispatcher,
        ISystemAccessibilityService accessibility,
        ILogger<GamesViewModel> logger)
        : base(logger)
    {
        _adaptive = adaptive;
        _scoring = scoring;
        _sessions = sessions;
        _images = images;
        _navigation = navigation;
        _dialogs = dialogs;
        _settings = settings;
        _dispatcher = dispatcher;
        _accessibility = accessibility;
        showDecorations = ResolveShowDecorations();
        tileColumns = ResponsiveGridColumns.Games.GetColumns(settings.Current.TextScale);
        foreach (var definition in QuizCatalog.All)
        {
            var tile = CreateTile(definition.QuizType);
            tile.PlaceInGrid(Tiles.Count, tileColumns);
            Tiles.Add(tile);
        }
    }

    /// <summary>Gets one tile per playable game.</summary>
    public ObservableCollection<GameTileViewModel> Tiles { get; } = new();

    /// <summary>Gets the rows the game tiles need with the current number of columns.</summary>
    public int TileRows => Math.Max(1, (Tiles.Count + TileColumns - 1) / TileColumns);

    /// <summary>
    /// Gets a value indicating whether the decorative menu background is shown (issue #61): only in the normal view,
    /// never in the simple view or with high contrast, like the decorations of the start page.
    /// </summary>
    public bool ShowDecorations
    {
        get => showDecorations;
        private set => SetProperty(ref showDecorations, value);
    }

    /// <summary>Reads the text size and the appearance again and follows later changes until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        RefreshColumns();
        RefreshDecorations();
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _settings.Changed += OnSettingsChanged;
        _accessibility.Changed += OnAccessibilityChanged;
    }

    /// <summary>Stops following changes of the text size and the appearance.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _settings.Changed -= OnSettingsChanged;
        _accessibility.Changed -= OnAccessibilityChanged;
    }

    private void OnSettingsChanged(object? sender, AppSettings e) => _dispatcher.Post(() =>
    {
        RefreshColumns();
        RefreshDecorations();
    });

    private void OnAccessibilityChanged(object? sender, SystemAccessibilityState e) => _dispatcher.Post(RefreshDecorations);

    private void RefreshDecorations() => ShowDecorations = ResolveShowDecorations();

    private bool ResolveShowDecorations() => DashboardAppearance.Resolve(_settings.Current, _accessibility.Current).ShowDecorations;

    private void RefreshColumns()
    {
        TileColumns = ResponsiveGridColumns.Games.GetColumns(_settings.Current.TextScale);
        for (var index = 0; index < Tiles.Count; index++)
        {
            Tiles[index].PlaceInGrid(index, TileColumns);
        }
    }

    /// <summary>Gets the text screen readers read for the random game tile.</summary>
    public string SurpriseAccessibleText => string.Join(". ", AppResources.GamesSurpriseTitle, AppResources.GamesSurpriseSubtitle);

    /// <summary>Loads the illustrations, the adaptive levels and the personal bests.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        BackgroundFile ??= await _images.GetArtFileAsync(GameArt.MenuBackground);
        SurpriseImageFile ??= await _images.GetArtFileAsync(GameArt.SurpriseTile);
        foreach (var tile in Tiles)
        {
            tile.ImageFile ??= await _images.GetArtFileAsync(GetTileArt(tile.QuizType));
            var recommendation = await _adaptive.RecommendAsync(tile.QuizType);
            tile.RecommendedLevel = recommendation.Level;
            tile.MaxSelectableLevel = recommendation.MaxSelectableLevel;
            tile.PersonalBest = await _scoring.GetPersonalBestAsync(tile.QuizType);
        }
    });

    /// <summary>Plays a game the adaptive engine picks, weaker cognitive dimensions more often.</summary>
    [RelayCommand]
    private Task SurpriseAsync() => RunSafeAsync(async () =>
    {
        var quizType = await _adaptive.ChooseQuizTypeAsync(QuizCatalog.All.Select(d => d.QuizType).ToList());
        await StartAsync(quizType, level: null);
    });

    private GameTileViewModel CreateTile(QuizType quizType) => quizType switch
    {
        QuizType.ImagePuzzle => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesImagePuzzleSubtitle, PlayAsync),
        QuizType.FindHugo => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesFindHugoSubtitle, PlayAsync),
        QuizType.DiceQuiz => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesDiceQuizSubtitle, PlayAsync),
        QuizType.Stroop => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesStroopSubtitle, PlayAsync),
        QuizType.SimonSays => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesSimonSaysSubtitle, PlayAsync),
        QuizType.ReactionTest => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesReactionTestSubtitle, PlayAsync),
        QuizType.Drawing => new GameTileViewModel(quizType, QuizPresentation.GetTitle(quizType), AppResources.GamesDrawingSubtitle, PlayAsync),
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no tile.")
    };

    private static string GetTileArt(QuizType quizType) => quizType switch
    {
        QuizType.ImagePuzzle => GameArt.ImagePuzzleTile,
        QuizType.FindHugo => GameArt.FindHugoTile,
        QuizType.DiceQuiz => GameArt.DiceQuizTile,
        QuizType.Stroop => GameArt.StroopTile,
        QuizType.SimonSays => GameArt.SimonSaysTile,
        QuizType.ReactionTest => GameArt.ReactionTestTile,
        QuizType.Drawing => GameArt.DrawingTile,
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no illustration.")
    };

    private static string GetRoute(QuizType quizType) => quizType switch
    {
        QuizType.ImagePuzzle => Routes.ImagePuzzle,
        QuizType.FindHugo => Routes.FindHugo,
        QuizType.DiceQuiz => Routes.DiceQuiz,
        QuizType.Stroop => Routes.Stroop,
        QuizType.SimonSays => Routes.SimonSays,
        QuizType.ReactionTest => Routes.ReactionTest,
        QuizType.Drawing => Routes.Drawing,
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no page.")
    };

    private Task PlayAsync(GameTileViewModel tile) => RunSafeAsync(() => StartAsync(tile.QuizType, level: null));

    /// <summary>
    /// Opens a game. A kept game of the same kind is offered to continue first; starting a new one ends it, which counts
    /// as an abort of the main user.
    /// </summary>
    private async Task StartAsync(QuizType quizType, int? level)
    {
        var kept = await _sessions.GetAsync(quizType);
        if (kept is not null)
        {
            var choice = await _dialogs.ChooseAsync(
                AppResources.GamesOpenGameTitle,
                AppResources.CommonCancel,
                [AppResources.GamesOpenGameContinue, AppResources.GamesOpenGameNew]);
            if (choice == AppResources.GamesOpenGameContinue)
            {
                await _navigation.PushAsync(GetRoute(quizType), ImagePuzzleViewModel.CreateParameters(level: null));
                return;
            }

            if (choice != AppResources.GamesOpenGameNew)
            {
                return;
            }

            await _scoring.RecordAbortAsync(new QuizAbort(quizType, kept.Player, kept.DifficultyLevel, GameAbortTrigger.EndedByUser, Reason: null));
            await _sessions.DeleteAsync(kept.Id);
        }

        await _navigation.PushAsync(GetRoute(quizType), ImagePuzzleViewModel.CreateParameters(level));
    }
}
