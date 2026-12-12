using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The open game card of the start page (issues #27, #28, #35): a game left in the middle is kept and offered to continue with
/// "Weiterspielen".
/// </summary>
public sealed partial class OpenGameCardViewModel : ObservableObject
{
    private readonly IGameSessionRepository _sessions;
    private readonly IImagePuzzleEngine _engine;
    private readonly IFindHugoEngine _findHugo;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly ILogger<OpenGameCardViewModel> _logger;

    [ObservableProperty]
    private bool hasOpenGame;

    [ObservableProperty]
    private string text = string.Empty;

    private string _route = Routes.GamesImagePuzzle;

    /// <summary>
    /// Initializes a new instance of the <see cref="OpenGameCardViewModel"/> class.
    /// </summary>
    public OpenGameCardViewModel(
        IGameSessionRepository sessions,
        IImagePuzzleEngine engine,
        IFindHugoEngine findHugo,
        IFeatureFlagService features,
        INavigationService navigation,
        ILogger<OpenGameCardViewModel> logger)
    {
        _sessions = sessions;
        _engine = engine;
        _findHugo = findHugo;
        _features = features;
        _navigation = navigation;
        _logger = logger;
    }

    /// <summary>Gets the text screen readers read for the card.</summary>
    public string AccessibleText => string.Join(". ", AppResources.OpenGameTitle, Text);

    /// <summary>Looks for a kept game; a damaged one is left to the game, which replaces it.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            var session = _features.IsEnabled(FeatureNames.Games) ? await _sessions.GetLatestAsync() : null;
            if (session?.QuizType is not (QuizType.ImagePuzzle or QuizType.FindHugo or QuizType.DiceQuiz))
            {
                HasOpenGame = false;
                return;
            }

            var culture = CultureInfo.CurrentCulture;
            _route = session.QuizType switch
            {
                QuizType.FindHugo => Routes.GamesFindHugo,
                QuizType.DiceQuiz => Routes.GamesDiceQuiz,
                _ => Routes.GamesImagePuzzle
            };
            try
            {
                Text = session.QuizType switch
                {
                    QuizType.FindHugo => DescribeFindHugo(session, culture),
                    QuizType.DiceQuiz => DescribeDiceQuiz(session, culture),
                    _ => DescribeImagePuzzle(session, culture)
                };
            }
            catch (FormatException)
            {
                Text = string.Format(culture, AppResources.PuzzleLevelFormat, session.DifficultyLevel);
            }

            OnPropertyChanged(nameof(AccessibleText));
            HasOpenGame = true;
        }
        catch (Exception ex)
        {
            // The card is optional; the start page stays usable.
            _logger.LogError(ex, "Reading the open game failed");
            HasOpenGame = false;
        }
    }

    /// <summary>Continues the kept game.</summary>
    [RelayCommand]
    private async Task ContinueAsync()
    {
        try
        {
            await _navigation.GoToAsync(_route);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the open game failed");
        }
    }

    private string DescribeImagePuzzle(GameSession session, CultureInfo culture)
    {
        var board = _engine.Restore(session).Board;
        return string.Format(culture, AppResources.OpenGameImagePuzzleFormat, session.DifficultyLevel, board.CorrectCount, board.PieceCount);
    }

    private static string DescribeDiceQuiz(GameSession session, CultureInfo culture)
    {
        var round = DiceQuizRound.Restore(session);
        return string.Format(culture, AppResources.OpenGameDiceQuizFormat, session.DifficultyLevel, Math.Min(round.QuestionIndex + 1, round.Questions.Count), round.Questions.Count);
    }

    private string DescribeFindHugo(GameSession session, CultureInfo culture)
    {
        var board = _findHugo.Restore(session).Board;
        return string.Format(culture, AppResources.OpenGameFindHugoFormat, session.DifficultyLevel, board.Hits, board.TargetCopies);
    }
}
