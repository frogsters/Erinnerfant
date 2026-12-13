namespace Erinnerfant.Services.Demo;

/// <summary>
/// The kinds of demo notifications of the demo area (issue #73), each shown in the notification channel of its real
/// counterpart.
/// </summary>
public enum DemoNotificationKind
{
    /// <summary>A hint with the elephant trumpet in the high-importance channel of the proactive cards.</summary>
    Reminder,

    /// <summary>A gentle impulse with the soft chime in the calm channel of the check-ins.</summary>
    GentleImpulse
}
