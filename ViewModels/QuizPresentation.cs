using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>Shared presentation of the quiz games.</summary>
public static class QuizPresentation
{
    /// <summary>Gets the German name of a game, as on its tile.</summary>
    /// <param name="quizType">The game.</param>
    public static string GetTitle(QuizType quizType) => Services.Quiz.QuizNames.GetTitle(quizType);
}
