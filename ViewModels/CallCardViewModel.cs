using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One recent call on the calls page with its "Worum ging es?" button.
/// </summary>
public sealed partial class CallCardViewModel
{
    private readonly Func<CallLogEntry, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallCardViewModel"/> class.
    /// </summary>
    /// <param name="call">The recent call.</param>
    /// <param name="timeProvider">Supplies today and the user's time zone.</param>
    /// <param name="open">Opens the note page of the call.</param>
    public CallCardViewModel(RecentCall call, TimeProvider timeProvider, Func<CallLogEntry, Task> open)
    {
        ArgumentNullException.ThrowIfNull(call);
        Entry = call.Entry;
        CallerName = CallerNames.Resolve(call.Person?.Name, call.Entry.ContactName, call.Entry.PhoneNumber);
        Detail = CallPresentation.FormatDetail(call.Entry.TimestampUtc, call.Entry.DurationSeconds, timeProvider);
        DirectionText = CallPresentation.GetDirectionText(call.Entry.Direction);
        Glyph = CallPresentation.GetGlyph(call.Entry.Direction);
        HasNote = call.HasNote;
        ButtonText = HasNote ? AppResources.CallCardEditButton : AppResources.CallNoteAskButton;
        _open = open;
    }

    /// <summary>Gets the call log entry.</summary>
    public CallLogEntry Entry { get; }

    /// <summary>Gets the person, contact name or number the call was with.</summary>
    public string CallerName { get; }

    /// <summary>Gets when and how long the call took.</summary>
    public string Detail { get; }

    /// <summary>Gets who called whom.</summary>
    public string DirectionText { get; }

    /// <summary>Gets the direction icon.</summary>
    public string Glyph { get; }

    /// <summary>Gets a value indicating whether a note on the call exists.</summary>
    public bool HasNote { get; }

    /// <summary>Gets the caption of the note button.</summary>
    public string ButtonText { get; }

    /// <summary>Gets the text announced by screen readers.</summary>
    public string AccessibleName => HasNote
        ? $"{CallerName}, {DirectionText}, {Detail}, {AppResources.CallCardNoted}"
        : $"{CallerName}, {DirectionText}, {Detail}";

    [RelayCommand]
    private Task OpenAsync() => _open(Entry);
}
