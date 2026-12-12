namespace Erinnerfant.Models.Quiz;

/// <summary>The origin of a <see cref="CatalogQuestion"/> (issue #44).</summary>
public enum QuestionSource
{
    /// <summary>Reworked from the Open Trivia Database (CC BY-SA 4.0).</summary>
    OpenTriviaDatabase,

    /// <summary>Built from Wikidata facts (CC0 1.0).</summary>
    Wikidata,

    /// <summary>Written by the Erinnerfant editors.</summary>
    Curated
}
