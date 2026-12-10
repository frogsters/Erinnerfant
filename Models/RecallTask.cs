using SQLite;

namespace Erinnerfant.Models;

/// <summary>
/// Result of a recall attempt.
/// </summary>
public enum RecallResult
{
    /// <summary>The event was remembered fully.</summary>
    Correct,

    /// <summary>The event was remembered partially.</summary>
    Partial,

    /// <summary>The event was not remembered.</summary>
    Incorrect,

    /// <summary>The task was skipped.</summary>
    Skipped
}

/// <summary>
/// A scheduled recall question for an event.
/// </summary>
public class RecallTask
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the event to recall.</summary>
    [Indexed]
    public Guid EventId { get; set; }

    /// <summary>Gets or sets when the task is due.</summary>
    [Indexed]
    public DateTime ScheduledFor { get; set; }

    /// <summary>Gets or sets the zero-based repetition stage that determined <see cref="ScheduledFor"/>.</summary>
    public int Stage { get; set; }

    /// <summary>Gets or sets the result; <c>null</c> while the task is open.</summary>
    public RecallResult? Result { get; set; }

    /// <summary>Gets or sets when the task was answered; <c>null</c> while the task is open.</summary>
    public DateTime? CompletedAt { get; set; }
}
