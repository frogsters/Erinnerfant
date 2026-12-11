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
    OpenGame = 5
}
