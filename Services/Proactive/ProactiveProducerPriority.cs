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
    Movement = 2,

    /// <summary>The morning routine (issue #49): one calm invitation after getting up.</summary>
    MorningRoutine = 3,

    /// <summary>The nudge while the elephant is sad or grumpy (issue #90).</summary>
    MoodHint = 4,

    /// <summary>The gentle daily check-ins (issue #37); they only fill what the budget leaves.</summary>
    CheckIns = 5
}
