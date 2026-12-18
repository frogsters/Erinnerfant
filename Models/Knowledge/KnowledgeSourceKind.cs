namespace Erinnerfant.Models.Knowledge;

/// <summary>
/// The module that owns and maintains a <see cref="KnowledgeEntry"/> (issue #139).
/// </summary>
public enum KnowledgeSourceKind
{
    /// <summary>Events and notes shown in the diary.</summary>
    Diary = 0,

    /// <summary>Call records.</summary>
    Calls = 1,

    /// <summary>People of the household and their relationships.</summary>
    People = 2,

    /// <summary>Condensed place visits.</summary>
    Places = 3,

    /// <summary>Photos of the curated memory galleries (issue #128).</summary>
    Galleries = 4,

    /// <summary>Answers to profile questions.</summary>
    Profile = 5
}
