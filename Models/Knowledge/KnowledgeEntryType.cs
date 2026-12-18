namespace Erinnerfant.Models.Knowledge;

/// <summary>
/// What kind of knowledge a <see cref="KnowledgeEntry"/> represents (issue #139).
/// </summary>
public enum KnowledgeEntryType
{
    /// <summary>Something that happened in the user's day.</summary>
    Event = 0,

    /// <summary>A person and their relationship to the user.</summary>
    Person = 1,

    /// <summary>A visit to a place.</summary>
    PlaceVisit = 2,

    /// <summary>A phone call with a contact.</summary>
    Call = 3,

    /// <summary>A curated gallery photo with its description and tags.</summary>
    Photo = 4,

    /// <summary>A profile fact the user shared with the app.</summary>
    ProfileFact = 5
}
