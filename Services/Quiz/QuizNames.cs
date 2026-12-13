using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Quiz;

/// <summary>The German names of the games.</summary>
public static class QuizNames
{
    /// <summary>Gets the German name of a game, as on its tile.</summary>
    /// <param name="quizType">The game.</param>
    /// <exception cref="ArgumentOutOfRangeException">The game has no name.</exception>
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
