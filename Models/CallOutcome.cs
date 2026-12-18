namespace Erinnerfant.Models;

/// <summary>
/// What happened in a phone call (issue #153): the direction together with whether a conversation took place.
/// </summary>
public enum CallOutcome
{
    /// <summary>An incoming call that was answered.</summary>
    IncomingAnswered,

    /// <summary>An incoming call that rang without being answered.</summary>
    Missed,

    /// <summary>An incoming call the user declined.</summary>
    Rejected,

    /// <summary>An outgoing call the other person answered.</summary>
    OutgoingAnswered,

    /// <summary>An outgoing call the other person did not answer.</summary>
    OutgoingUnanswered,

    /// <summary>A call entered by hand, whose direction is known but whose length is not.</summary>
    Manual,

    /// <summary>Any other entry, e.g. a voicemail.</summary>
    Other
}

/// <summary>
/// Rules that tell calls apart by their outcome and length (issue #153).
/// </summary>
public static class CallRules
{
    /// <summary>
    /// Answered calls shorter than this are ignored for the diary, the call note reminders and the knowledge database.
    /// </summary>
    public const int ShortCallThresholdSeconds = 15;

    /// <summary>The thresholds, in seconds, the caregiver can choose for short calls (issue #155); <c>0</c> keeps every call.</summary>
    public static readonly IReadOnlyList<int> ShortCallChoices = [0, 10, 15, 30, 60];

    /// <summary>Gets a value indicating whether <paramref name="seconds"/> is one of <see cref="ShortCallChoices"/>.</summary>
    public static bool IsValidShortCallSeconds(int seconds) => ShortCallChoices.Contains(seconds);

    /// <summary>
    /// Gets a value indicating whether a call is a real conversation: answered in either direction, and not shorter than
    /// <paramref name="shortCallSeconds"/>. Only such calls withdraw a callback card (issue #155).
    /// </summary>
    public static bool IsRealConversation(CallRecord call, int shortCallSeconds)
    {
        ArgumentNullException.ThrowIfNull(call);
        var outcome = GetOutcome(call);
        return IsConversation(outcome) && !IsShortConversation(outcome, call.DurationSeconds, shortCallSeconds);
    }

    /// <summary>Gets the outcome of a detected or logged call.</summary>
    /// <param name="direction">The stored direction.</param>
    /// <param name="durationSeconds">The talk time in seconds; <c>0</c> for calls that did not connect.</param>
    /// <param name="isManual">Whether the call was entered by hand.</param>
    public static CallOutcome GetOutcome(CallDirection direction, int durationSeconds, bool isManual = false)
    {
        if (isManual)
        {
            return CallOutcome.Manual;
        }

        return direction switch
        {
            CallDirection.Incoming => durationSeconds > 0 ? CallOutcome.IncomingAnswered : CallOutcome.Missed,
            CallDirection.Outgoing => durationSeconds > 0 ? CallOutcome.OutgoingAnswered : CallOutcome.OutgoingUnanswered,
            CallDirection.Missed => CallOutcome.Missed,
            CallDirection.Rejected => CallOutcome.Rejected,
            _ => CallOutcome.Other
        };
    }

    /// <summary>Gets the outcome of a recorded call.</summary>
    public static CallOutcome GetOutcome(CallRecord call)
    {
        ArgumentNullException.ThrowIfNull(call);
        return GetOutcome(call.Direction, call.DurationSeconds, call.IsManual);
    }

    /// <summary>Gets the outcome of a call log entry.</summary>
    public static CallOutcome GetOutcome(CallLogEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return GetOutcome(entry.Direction, entry.DurationSeconds);
    }

    /// <summary>Gets a value indicating whether the outcome is a conversation, i.e. an answered call in either direction.</summary>
    public static bool IsConversation(CallOutcome outcome) =>
        outcome is CallOutcome.IncomingAnswered or CallOutcome.OutgoingAnswered or CallOutcome.Manual;

    /// <summary>
    /// Gets a value indicating whether an answered call was shorter than <see cref="ShortCallThresholdSeconds"/>.
    /// Calls that were not answered and manual calls are never short calls.
    /// </summary>
    public static bool IsShortConversation(
        CallOutcome outcome,
        int durationSeconds,
        int shortCallSeconds = ShortCallThresholdSeconds) =>
        outcome is CallOutcome.IncomingAnswered or CallOutcome.OutgoingAnswered
        && durationSeconds < shortCallSeconds;

    /// <summary>Gets a value indicating whether a recorded call is a short answered call.</summary>
    public static bool IsShortConversation(CallRecord call)
    {
        ArgumentNullException.ThrowIfNull(call);
        return IsShortConversation(GetOutcome(call), call.DurationSeconds);
    }

    /// <summary>Gets a value indicating whether a recorded call is an answered call shorter than <paramref name="shortCallSeconds"/>.</summary>
    public static bool IsShortConversation(CallRecord call, int shortCallSeconds)
    {
        ArgumentNullException.ThrowIfNull(call);
        return IsShortConversation(GetOutcome(call), call.DurationSeconds, shortCallSeconds);
    }
}
