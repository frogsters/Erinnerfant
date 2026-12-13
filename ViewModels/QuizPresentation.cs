using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>Shared presentation of the quiz games.</summary>
public static class QuizPresentation
{
    /// <summary>Gets the German name of a game, as on its tile.</summary>
    /// <param name="quizType">The game.</param>
    public static string GetTitle(QuizType quizType) => quizType switch
    {
        QuizType.ImagePuzzle => AppResources.GamesImagePuzzleTitle,
        QuizType.FindHugo => AppResources.GamesFindHugoTitle,
        QuizType.DiceQuiz => AppResources.GamesDiceQuizTitle,
        QuizType.Stroop => AppResources.GamesStroopTitle,
        QuizType.SimonSays => AppResources.GamesSimonSaysTitle,
        QuizType.ReactionTest => AppResources.GamesReactionTestTitle,
        QuizType.Drawing => AppResources.GamesDrawingTitle,
        QuizType.DiaryRecall => AppResources.RecallQuizTitle,
        _ => throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game has no name.")
    };
}
