namespace Erinnerfant.Models;

/// <summary>
/// Source of an event entry.
/// </summary>
public enum EventSource
{
    Manual,
    Voice,
    Calendar,
    CallLog
}

/// <summary>
/// A logged daily event.
/// </summary>
public class Event
{
    public Guid Id { get; set; }

    public DateTime Date { get; set; }

    public string Title { get; set; } = string.Empty;

    public EventSource Source { get; set; }

    public Guid CreatedByPersonId { get; set; }

    public Guid? HouseholdId { get; set; }
}
