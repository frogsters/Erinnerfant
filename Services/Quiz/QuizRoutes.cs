using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>The pages of the playable games.</summary>
public static class QuizRoutes
{
    /// <summary>Gets the registered route of the page of <paramref name="quizType"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The game has no page.</exception>
    public static string GetRoute(QuizType quizType) => quizType switch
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
}
