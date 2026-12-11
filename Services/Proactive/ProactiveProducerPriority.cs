namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Order in which the periodic worker asks its producers when the budget is short (issue #22): appointments before
/// contact reminders before movement hints. Medications are handled separately and never compete for this budget.
/// </summary>
public enum ProactiveProducerPriority
{
    /// <summary>Upcoming appointments.</summary>
    Appointments = 0,

    /// <summary>Gentle call reminders, one person per card.</summary>
    ContactReminders = 1,

    /// <summary>Hints about movement and places.</summary>
    Movement = 2
}
