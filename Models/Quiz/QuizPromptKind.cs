namespace Erinnerfant.Models.Quiz;

/// <summary>The senior-friendly prompt types of a question source (issue #49); every type is answered by tapping, never by typing.</summary>
public enum QuizPromptKind
{
    /// <summary>A catalog question with four answer chips.</summary>
    MultipleChoice,

    /// <summary>"Lückentext": a sentence with one blanked keyword and four chips, one of them right.</summary>
    Cloze,

    /// <summary>A recalled statement that is either true or gently altered, answered with "Ja" or "Nein".</summary>
    YesNo,

    /// <summary>"Gestern oder letzte Woche?": placing a diary entry in time.</summary>
    Temporal,

    /// <summary>A picture riddle showing one photo with two to four text answer chips (issue #141).</summary>
    PictureChoice,

    /// <summary>A picture riddle asking which of two to four shown photos matches a person, place or gallery (issue #141).</summary>
    PictureMatch
}
