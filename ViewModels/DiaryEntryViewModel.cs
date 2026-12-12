using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One entry of the diary timeline: a one-line summary such as "Anruf mit Tochter · 12 Minuten" with a large icon, which
/// expands inline on tap to its details, or a frameless photo tile.
/// </summary>
public sealed partial class DiaryEntryViewModel : ObservableObject
{
    private readonly Func<DiaryEntryViewModel, Task>? _callBack;

    [ObservableProperty]
    private bool isExpanded;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryEntryViewModel"/> class for a plain read-only line.
    /// </summary>
    public DiaryEntryViewModel(string timeText, string glyph, string text, string detail, string accessibleText)
        : this(DiaryEntryKind.Other, timeText, glyph, text, detail, accessibleText)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryEntryViewModel"/> class.
    /// </summary>
    /// <param name="kind">The kind of entry, which selects icon and tint.</param>
    /// <param name="timeText">The time of day, e.g. "14:05"; empty if the entry only knows its day.</param>
    /// <param name="glyph">The icon of the kind of entry.</param>
    /// <param name="text">The main text.</param>
    /// <param name="detail">The additional text, e.g. a duration; empty if none.</param>
    /// <param name="accessibleText">The complete line as read by screen readers.</param>
    /// <param name="details">The details shown when expanded.</param>
    /// <param name="callBack">Calls the other party of a call back; <c>null</c> where calling back is not offered.</param>
    public DiaryEntryViewModel(
        DiaryEntryKind kind,
        string timeText,
        string glyph,
        string text,
        string detail,
        string accessibleText,
        DiaryEntryDetails? details = null,
        Func<DiaryEntryViewModel, Task>? callBack = null)
    {
        Kind = kind;
        TimeText = timeText;
        Glyph = glyph;
        Text = text;
        Detail = detail;
        AccessibleText = accessibleText;
        Details = details ?? DiaryEntryDetails.Empty;
        _callBack = callBack;
    }

    /// <summary>Gets the kind of entry.</summary>
    public DiaryEntryKind Kind { get; }

    /// <summary>Gets the time of day, e.g. "14:05"; empty if the entry only knows its day.</summary>
    public string TimeText { get; }

    /// <summary>Gets the icon of the kind of entry.</summary>
    public string Glyph { get; }

    /// <summary>Gets the main text.</summary>
    public string Text { get; }

    /// <summary>Gets the additional text, e.g. a location or duration; empty if none.</summary>
    public string Detail { get; }

    /// <summary>Gets the complete line as read by screen readers.</summary>
    public string AccessibleText { get; }

    /// <summary>Gets the details shown when expanded.</summary>
    public DiaryEntryDetails Details { get; }

    /// <summary>Gets the local time ordering the entry among the photo tiles of the timeline.</summary>
    public DateTime SortTime { get; init; }

    /// <summary>Gets the photo tile of a <see cref="DiaryEntryKind.Photos"/> entry, otherwise <c>null</c>.</summary>
    public DiaryPhotoTileViewModel? PhotoTile { get; init; }

    /// <summary>Gets a value indicating whether the time of day is shown.</summary>
    public bool HasTime => !string.IsNullOrEmpty(TimeText);

    /// <summary>Gets a value indicating whether <see cref="Detail"/> is shown.</summary>
    public bool HasDetail => !string.IsNullOrEmpty(Detail);

    /// <summary>Gets the one-line summary: the text and, if any, the detail.</summary>
    public string Summary => HasDetail ? $"{Text} · {Detail}" : Text;

    /// <summary>Gets a value indicating whether the entry is a photo tile instead of a line.</summary>
    public bool IsPhotoTile => PhotoTile is not null;

    /// <summary>Gets a value indicating whether the entry is shown as a line with an icon.</summary>
    public bool IsLine => PhotoTile is null;

    /// <summary>Gets a value indicating whether the entry is a call (bluish).</summary>
    public bool IsCall => Kind == DiaryEntryKind.Call;

    /// <summary>Gets a value indicating whether the entry is a trip (greenish).</summary>
    public bool IsTrip => Kind == DiaryEntryKind.Trip;

    /// <summary>Gets a value indicating whether the entry is a personal note (warm neutral).</summary>
    public bool IsNote => Kind == DiaryEntryKind.Note;

    /// <summary>Gets a value indicating whether the entry is neither call, trip nor note.</summary>
    public bool IsOther => Kind == DiaryEntryKind.Other;

    /// <summary>Gets a value indicating whether a personal note is attached.</summary>
    public bool HasNote => !string.IsNullOrEmpty(Details.Note);

    /// <summary>Gets a value indicating whether the subtle note icon is shown on the right of a call.</summary>
    public bool ShowsNoteIndicator => IsCall && HasNote;

    /// <summary>Gets a value indicating whether a photo preview is attached.</summary>
    public bool HasPhoto => Details.Photo is not null;

    /// <summary>Gets a value indicating whether the callback button is shown: a call with a number or a linked contact.</summary>
    public bool CanCallBack => _callBack is not null && IsCall && (!string.IsNullOrWhiteSpace(Details.PhoneNumber) || Details.ContactId is not null);

    /// <summary>Gets a value indicating whether a tap expands the entry.</summary>
    public bool CanExpand => !IsPhotoTile && (Details.Lines.Count > 0 || HasNote || HasPhoto || CanCallBack);

    /// <summary>Expands or collapses the details inline; the summary stays on top.</summary>
    [RelayCommand]
    private void Toggle()
    {
        if (CanExpand)
        {
            IsExpanded = !IsExpanded;
        }
    }

    /// <summary>Calls the other party of the call back with one tap.</summary>
    [RelayCommand]
    private Task CallBackAsync() => CanCallBack ? _callBack!(this) : Task.CompletedTask;
}
