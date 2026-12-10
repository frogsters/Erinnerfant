namespace Erinnerfant.Models;

/// <summary>
/// Result of a recall attempt.
/// </summary>
public enum RecallResult
{
    Correct,
    Partial,
    Incorrect,
    Skipped
}

/// <summary>
/// A recall task for an event.
/// </summary>
public class RecallTask
{
    public Guid Id { get; set; }

    public Guid EventId { get; set; }

    public DateTime ScheduledFor { get; set; }

    public RecallResult? Result { get; set; }
}
