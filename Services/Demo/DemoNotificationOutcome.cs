namespace Erinnerfant.Services.Demo;

/// <summary>What happened to a triggered demo notification (issue #73).</summary>
public enum DemoNotificationOutcome
{
    /// <summary>The notification was handed to the system right away.</summary>
    Shown,

    /// <summary>The notification follows after the chosen delay.</summary>
    Scheduled
}
