using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The games menu (issues #26, #27, #28): an illustrated tile per game with the adaptive level and the personal best, a manual
/// level choice and a random game. A kept game is offered to continue before a new one replaces it.
/// </summary>
public sealed partial class GamesViewModel : ViewModelBase
{
    /// <summary>The number of game tiles side by side in one row of the menu.</summary>
    public const int TileColumns = 2;

    private readonly IAdaptiveEngine _adaptive;
    private readonly IScoringEngine _scoring;
    private readonly IGameSessionRepository _sessions;
    private readonly IGameImageStore _images;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;

    [ObservableProperty]
    private string? backgroundFile;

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
        ILogger<GamesViewModel> logger)
        : base(logger)
    {
        _adaptive = adaptive;
        _scoring = scoring;
        _sessions = sessions;
        _images = images;
        _navigation = navigation;
        _dialogs = dialogs;
        foreach (var definition in QuizCatalog.All)
        {
            var tile = CreateTile(definition.QuizType);
            tile.PlaceInGrid(Tiles.Count, TileColumns);
            Tiles.Add(tile);
        }
    }

    /// <summary>Gets one tile per playable game.</summary>
    public ObservableCollection<GameTileViewModel> Tiles { get; } = new();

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
        QuizType.ImagePuzzle => new GameTileViewModel(quizType, AppResources.GamesImagePuzzleTitle, AppResources.GamesImagePuzzleSubtitle, PlayAsync, ChooseLevelAsync),
        QuizType.FindHugo => new GameTileViewModel(quizType, AppResources.GamesFindHugoTitle, AppResources.GamesFindHugoSubtitle, PlayAsync, ChooseLevelAsync),
        QuizType.DiceQuiz => new GameTileViewModel(quizType, AppResources.GamesDiceQuizTitle, AppResources.GamesDiceQuizSubtitle, PlayAsync, ChooseLevelAsync),
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no tile.")
    };

    private static string GetTileArt(QuizType quizType) => quizType switch
    {
        QuizType.ImagePuzzle => GameArt.ImagePuzzleTile,
        QuizType.FindHugo => GameArt.FindHugoTile,
        QuizType.DiceQuiz => GameArt.DiceQuizTile,
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no illustration.")
    };

    private static string GetRoute(QuizType quizType) => quizType switch
    {
        QuizType.ImagePuzzle => Routes.ImagePuzzle,
        QuizType.FindHugo => Routes.FindHugo,
        QuizType.DiceQuiz => Routes.DiceQuiz,
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no page.")
    };

    private Task PlayAsync(GameTileViewModel tile) => RunSafeAsync(() => StartAsync(tile.QuizType, level: null));

    private Task ChooseLevelAsync(GameTileViewModel tile) => RunSafeAsync(async () =>
    {
        var culture = CultureInfo.CurrentCulture;
        var options = Enumerable.Range(1, Math.Max(1, tile.MaxSelectableLevel))
            .Select(level => string.Format(culture, AppResources.GamesLevelOptionFormat, level))
            .ToList();
        var choice = await _dialogs.ChooseAsync(AppResources.GamesChooseLevelTitle, AppResources.CommonCancel, options);
        var index = choice is null ? -1 : options.IndexOf(choice);
        if (index >= 0)
        {
            await StartAsync(tile.QuizType, index + 1);
        }
    });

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
