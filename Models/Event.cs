using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// Source of an event entry; stored as its numeric value, so new sources are only ever appended.
/// </summary>
public enum EventSource
{
    /// <summary>Typed in by the user.</summary>
    Manual,

    /// <summary>Captured via speech recognition.</summary>
    Voice,

    /// <summary>Imported from the device calendar.</summary>
    Calendar,

    /// <summary>
    /// A note on a phone call ("Anruf"), captured after a call detected in the Android call log or
    /// entered manually with a contact.
    /// </summary>
    CallLog,

    /// <summary>Created automatically when a list entry was checked off.</summary>
    List
}

/// <summary>
/// A logged daily event.
/// </summary>
public class Event
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the day the event happened.</summary>
    [Indexed]
    public DateTime Date { get; set; }

    /// <summary>
    /// Gets or sets when the event happened or was logged in UTC; orders the events of a day in the diary.
    /// <c>null</c> for events of app versions before 1.5, which only know their <see cref="Date"/>.
    /// </summary>
    public DateTime? LoggedAtUtc { get; set; }

    /// <summary>Gets or sets the short description of the event.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets how the event was captured.</summary>
    public EventSource Source { get; set; }

    /// <summary>
    /// Gets or sets the id of the entity the event was derived from, e.g. the <see cref="ListItem"/>
    /// for <see cref="EventSource.List"/> or the <see cref="CallRecord"/> for <see cref="EventSource.CallLog"/>;
    /// <c>null</c> for events entered by the user.
    /// </summary>
    [Indexed]
    public Guid? SourceReferenceId { get; set; }

    /// <summary>
    /// Gets or sets the person the event is about, e.g. the caller of an <see cref="EventSource.CallLog"/>
    /// note; <c>null</c> if the event concerns no known person.
    /// </summary>
    [Indexed]
    public Guid? PersonId { get; set; }

    /// <summary>Gets or sets the person who logged the event.</summary>
    public Guid CreatedByPersonId { get; set; }

    /// <summary>Gets or sets the household for later sharing; <c>null</c> while sharing is not used.</summary>
    public Guid? HouseholdId { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the admin excluded this record from scoring and proactive evaluation
    /// (soft exclude, issues #22 and #26); the raw record is kept for audit and can be included again.
    /// </summary>
    public bool IsExcludedFromScoring { get; set; }
}
