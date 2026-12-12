namespace Erinnerfant.Services.Matching;

/// <summary>Whether an utterance says yes or no, decided by its last clear signal word (issue #35).</summary>
public enum AnswerPolarity
{
    /// <summary>No clear yes or no.</summary>
    None,

    /// <summary>A clear yes, e.g. "ja", "doch" or "eigentlich schon".</summary>
    Yes,

    /// <summary>A clear no, e.g. "nein", "glaube nicht" or "auf keinen Fall".</summary>
    No
}
