namespace Erinnerfant.Models.Quiz;

/// <summary>Where the prompts of a quiz round come from (issue #49); chosen at launch time.</summary>
public enum QuizQuestionSourceKind
{
    /// <summary>The standard source: the question catalog (issue #44).</summary>
    Catalog,

    /// <summary>The day-specific recall prompts built from the diary of yesterday and the last week.</summary>
    Diary
}
