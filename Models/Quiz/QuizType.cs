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
    ImagePuzzle = 1
}
