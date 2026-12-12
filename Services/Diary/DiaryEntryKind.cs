namespace Erinnerfant.Services.Diary;

/// <summary>
/// The visually distinct kinds of diary entries, each with its own large icon and tint.
/// </summary>
public enum DiaryEntryKind
{
    /// <summary>Appointments, place stays, checked list entries and everything else; neutral.</summary>
    Other,

    /// <summary>A phone call; bluish.</summary>
    Call,

    /// <summary>A trip with the vehicle; greenish.</summary>
    Trip,

    /// <summary>A personal note, typed or spoken; warm neutral.</summary>
    Note,

    /// <summary>A photo tile summarizing the photos of a day or part of a day; frameless.</summary>
    Photos
}
