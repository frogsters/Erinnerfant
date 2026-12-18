namespace Erinnerfant.Models;

/// <summary>
/// Kind of a <see cref="ProactiveCard"/>; stored as a number, so existing values must never change and new kinds are
/// appended only.
/// </summary>
public enum ProactiveCardType
{
    /// <summary>Any other hint.</summary>
    General = 0,

    /// <summary>A gentle suggestion to call one contact again; one person per card.</summary>
    ContactReminder = 1,

    /// <summary>An upcoming appointment.</summary>
    Appointment = 2,

    /// <summary>A hint about movement or places, e.g. a recognized trip.</summary>
    Movement = 3,

    /// <summary>An invitation to the daily quiz sequence (issue #26).</summary>
    QuizInvitation = 4,

    /// <summary>A started game that can be continued (issue #27).</summary>
    OpenGame = 5,

    /// <summary>A gentle reminder to note what a finished phone call was about (issue #33).</summary>
    CallNote = 6,

    /// <summary>A sample hint of the demo mode (issue #33); retired as soon as the demo mode is switched off.</summary>
    Demo = 7,

    /// <summary>A gentle daily check-in inviting to a small activity (issue #37).</summary>
    CheckIn = 8,

    /// <summary>The morning invitation to look back on yesterday and the last week, followed by a recall quiz (issue #49).</summary>
    MorningRoutine = 9,

    /// <summary>A nudge while the elephant is sad or grumpy, naming the weakest activity (issue #90).</summary>
    MoodHint = 10,

    /// <summary>A suggestion to call back after a missed call or an unanswered outgoing call (issue #153).</summary>
    Callback = 11
}
