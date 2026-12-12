namespace Erinnerfant.ViewModels;

/// <summary>
/// The details of a diary entry shown when it is expanded.
/// </summary>
public sealed record DiaryEntryDetails
{
    /// <summary>Gets details without any content.</summary>
    public static DiaryEntryDetails Empty { get; } = new();

    /// <summary>Gets the labeled lines, e.g. start, destination, time and duration.</summary>
    public IReadOnlyList<DiaryDetailLine> Lines { get; init; } = [];

    /// <summary>Gets the full personal note, or <c>null</c>.</summary>
    public string? Note { get; init; }

    /// <summary>Gets the single photo preview taken during the entry, or <c>null</c>.</summary>
    public DiaryPhotoTileViewModel? Photo { get; init; }

    /// <summary>Gets the phone number of a call, or <c>null</c> if unknown.</summary>
    public string? PhoneNumber { get; init; }

    /// <summary>Gets the contact of a call whose number is used if the call has none, or <c>null</c>.</summary>
    public Guid? ContactId { get; init; }
}

/// <summary>
/// One labeled line of the expanded details, e.g. "Ziel: Billa".
/// </summary>
/// <param name="Label">The label, e.g. "Ziel".</param>
/// <param name="Value">The value, e.g. "Billa".</param>
public sealed record DiaryDetailLine(string Label, string Value);
