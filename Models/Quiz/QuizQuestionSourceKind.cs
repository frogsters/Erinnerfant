namespace Erinnerfant.Models.Quiz;

/// <summary>Where the prompts of a quiz round come from (issues #49, #138); chosen at launch time.</summary>
public enum QuizQuestionSourceKind
{
    /// <summary>The standard source: the question catalog (issue #44).</summary>
    Catalog,

    /// <summary>The day-specific recall prompts built from the diary of yesterday and the last week.</summary>
    Diary,

    /// <summary>Personal recall prompts built from the local knowledge database (issue #139).</summary>
    Knowledge,

    /// <summary>Picture riddle prompts built from curated gallery photos the user knows (issue #141).</summary>
    PictureRiddle
}
