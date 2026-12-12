namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Kind of a quiz game of the training system (issue #26); stored as a number, so existing values must never change and
/// new kinds are appended only.
/// </summary>
public enum QuizType
{
    /// <summary>No quiz, e.g. a score of another scored activity.</summary>
    None = 0,

    /// <summary>The picture puzzle: a photo cut into pieces that are put back together (issue #27).</summary>
    ImagePuzzle = 1,

    /// <summary>"Finde Hugo": contact cards are memorized face up and a named person is found again face down (issue #28).</summary>
    FindHugo = 2,

    /// <summary>"Durchgerüttelt": items are remembered across intermediate questions and recalled at the end (issue #35).</summary>
    DiceQuiz = 3,

    /// <summary>"Startampel": the Stroop test in Formula 1 design, tapping the ink color of a color word (issue #45).</summary>
    Stroop = 4,

    /// <summary>"Klangfolge": Simon-Says, repeating a tone sequence on four colored pads (issue #46).</summary>
    SimonSays = 5,

    /// <summary>"Blitzschnell": the reaction test, tapping a red field as fast as possible after a varying wait (issue #47).</summary>
    ReactionTest = 6,

    /// <summary>"Malstunde": tracing a template with the finger, checked for rough position and completeness (issue #48).</summary>
    Drawing = 7,

    /// <summary>"Erinnerungs-Quiz": recalling yesterday and the last week from the diary in the morning routine (issue #49).</summary>
    DiaryRecall = 8
}
