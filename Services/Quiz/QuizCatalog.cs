using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The playable games of the training system (issue #26); new games are added here once they are playable.
/// </summary>
public static class QuizCatalog
{
    private static readonly QuizDefinition[] Definitions =
    [
        new(QuizType.ImagePuzzle, CognitiveDimension.SpatialOrientation, ImagePuzzleLevelCatalog.StandardLevelCount, ImagePuzzleLevelCatalog.MaxLevel),
        new(QuizType.FindHugo, CognitiveDimension.ShortTermMemory, FindHugoLevelCatalog.StandardLevelCount, FindHugoLevelCatalog.MaxLevel),
        new(QuizType.DiceQuiz, CognitiveDimension.ShortTermMemory, DiceQuizLevelCatalog.StandardLevelCount, DiceQuizLevelCatalog.MaxLevel),
        new(QuizType.Stroop, CognitiveDimension.ExecutiveControl, StroopLevelCatalog.StandardLevelCount, StroopLevelCatalog.MaxLevel),
        new(QuizType.SimonSays, CognitiveDimension.AuditoryWorkingMemory, SimonSaysLevelCatalog.StandardLevelCount, SimonSaysLevelCatalog.MaxLevel, CognitiveDimension.Reaction),
        new(QuizType.ReactionTest, CognitiveDimension.Reaction, ReactionTestLevelCatalog.StandardLevelCount, ReactionTestLevelCatalog.MaxLevel),
        new(QuizType.Drawing, CognitiveDimension.FineMotor, DrawingLevelCatalog.StandardLevelCount, DrawingLevelCatalog.MaxLevel, CognitiveDimension.SpatialOrientation)
    ];

    /// <summary>Gets the playable games in menu order.</summary>
    public static IReadOnlyList<QuizDefinition> All => Definitions;

    /// <summary>Gets the definition of a playable game.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The game is not playable.</exception>
    public static QuizDefinition Get(QuizType quizType) =>
        Definitions.FirstOrDefault(d => d.QuizType == quizType)
        ?? throw new ArgumentOutOfRangeException(nameof(quizType), quizType, "The game is not playable.");
}
