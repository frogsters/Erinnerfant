namespace Erinnerfant.Models;

/// <summary>
/// A due recall task together with the event it asks about.
/// </summary>
/// <param name="Task">The open recall task.</param>
/// <param name="Event">The event to remember.</param>
public sealed record RecallItem(RecallTask Task, Event Event);
