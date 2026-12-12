namespace Erinnerfant.Models.Quiz;

/// <summary>The topic of a <see cref="CatalogQuestion"/> in the question catalog (issue #44).</summary>
public enum QuestionTopic
{
    /// <summary>General knowledge ("Allgemeinwissen").</summary>
    GeneralKnowledge,

    /// <summary>Everyday life ("Alltag").</summary>
    EverydayLife,

    /// <summary>General historical and generational knowledge ("Biografie"), never personal profile questions.</summary>
    Biography,

    /// <summary>Kinship, family customs, celebrations and proverbs ("Familie"), never personal profile questions.</summary>
    Family
}
