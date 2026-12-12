namespace Erinnerfant.Services.Quiz;

/// <summary>One intermediate question of a "Durchgerüttelt" round (issue #35): an everyday or a profile-building question.</summary>
/// <param name="Id">The identifier of the catalog question.</param>
/// <param name="Text">The German question.</param>
/// <param name="Options">The answer buttons; empty for free answers.</param>
/// <param name="Everyday">The everyday question, or <c>null</c>.</param>
/// <param name="Profile">The profile question, or <c>null</c>.</param>
public sealed record DiceQuizQuestion(string Id, string Text, IReadOnlyList<string> Options, EverydayQuestion? Everyday, ProfileQuestion? Profile)
{
    /// <summary>Gets a value indicating whether the question builds the profile.</summary>
    public bool IsProfile => Profile is not null;

    /// <summary>Gets the question of a catalog identifier.</summary>
    /// <exception cref="FormatException">The identifier is unknown.</exception>
    public static DiceQuizQuestion FromId(string id)
    {
        if (EverydayQuestionCatalog.Find(id) is { } everyday)
        {
            return new DiceQuizQuestion(id, everyday.Text, everyday.Options, everyday, null);
        }

        if (ProfileQuestionCatalog.Find(id) is { } profile)
        {
            return new DiceQuizQuestion(id, profile.QuestionText, [], null, profile);
        }

        throw new FormatException($"Unknown question {id}.");
    }
}

/// <summary>The steps of a "Durchgerüttelt" round.</summary>
public enum DiceQuizPhase
{
    /// <summary>The items are shown to be remembered.</summary>
    Memorizing = 0,

    /// <summary>The intermediate questions are asked.</summary>
    Distracting = 1,

    /// <summary>The core question asks for the remembered items.</summary>
    Recalling = 2
}

/// <summary>The feedback to an intermediate answer.</summary>
public enum DiceQuizFeedback
{
    /// <summary>A right answer to a knowledge question.</summary>
    Right,

    /// <summary>A wrong answer; the right one is shown gently.</summary>
    Wrong,

    /// <summary>An opinion or profile answer: thank you.</summary>
    Thanks,

    /// <summary>The answer was not recognized and is discarded.</summary>
    NotRecognized,

    /// <summary>The question was skipped.</summary>
    Skipped
}

/// <summary>The feedback to an intermediate answer with the right answer of a wrong one.</summary>
/// <param name="Kind">The kind of feedback.</param>
/// <param name="CorrectAnswer">The right answer after a wrong one, otherwise <c>null</c>.</param>
public sealed record DiceQuizAnswerFeedback(DiceQuizFeedback Kind, string? CorrectAnswer = null);

/// <summary>The silent measures of the "Durchgerüttelt" for engine and admin, never shown to the player (issue #35).</summary>
/// <param name="ProfileStability">The share of repeated profile answers agreeing with the earlier one, or <c>null</c>.</param>
/// <param name="DistractionResistance">The recall hit rate with many intermediate questions relative to few, from 0 to 1, or <c>null</c>.</param>
public sealed record DiceQuizInsights(double? ProfileStability, double? DistractionResistance)
{
    /// <summary>Rounds with at most this many intermediate questions count as little distraction.</summary>
    public const int FewDistractors = 3;

    /// <summary>Rounds with at least this many intermediate questions count as much distraction.</summary>
    public const int ManyDistractors = 7;

    /// <summary>Calculates the distraction resistance from round records; needs a round of each kind.</summary>
    public static double? CalculateDistractionResistance(IEnumerable<(int Distractors, double Accuracy)> rounds)
    {
        var list = rounds.ToList();
        var few = list.Where(r => r.Distractors <= FewDistractors).Select(r => r.Accuracy).ToList();
        var many = list.Where(r => r.Distractors >= ManyDistractors).Select(r => r.Accuracy).ToList();
        if (few.Count == 0 || many.Count == 0)
        {
            return null;
        }

        var baseline = few.Average();
        return baseline <= 0 ? (many.Average() > 0 ? 1 : null) : Math.Round(Math.Clamp(many.Average() / baseline, 0, 1), 3);
    }
}
