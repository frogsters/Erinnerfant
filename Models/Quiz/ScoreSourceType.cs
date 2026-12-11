namespace Erinnerfant.Models.Quiz;

/// <summary>
/// Kind of activity that produced a <see cref="ScoreEntry"/>, so the admin statistics can filter by source (issue #26);
/// stored as a number, so existing values must never change and new kinds are appended only.
/// </summary>
public enum ScoreSourceType
{
    /// <summary>A quiz game; <see cref="ScoreEntry.QuizType"/> names the game.</summary>
    Quiz = 0,

    /// <summary>Recalling a phone call.</summary>
    CallRecall = 1,

    /// <summary>A location or orientation question.</summary>
    OrientationQuiz = 2,

    /// <summary>Engagement with the diary.</summary>
    DiaryInteraction = 3
}
