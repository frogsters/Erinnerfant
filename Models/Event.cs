using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// Source of an event entry.
/// </summary>
public enum EventSource
{
    /// <summary>Typed in by the user.</summary>
    Manual,

    /// <summary>Captured via speech recognition.</summary>
    Voice,

    /// <summary>Imported from the device calendar.</summary>
    Calendar,

    /// <summary>Derived from the call log.</summary>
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

    /// <summary>Gets or sets the short description of the event.</summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>Gets or sets how the event was captured.</summary>
    public EventSource Source { get; set; }

    /// <summary>
    /// Gets or sets the id of the entity the event was derived from, e.g. the <see cref="ListItem"/>
    /// for <see cref="EventSource.List"/>; <c>null</c> for events entered by the user.
    /// </summary>
    [Indexed]
    public Guid? SourceReferenceId { get; set; }

    /// <summary>Gets or sets the person who logged the event.</summary>
    public Guid CreatedByPersonId { get; set; }

    /// <summary>Gets or sets the household for later sharing; <c>null</c> while sharing is not used.</summary>
    public Guid? HouseholdId { get; set; }
}
