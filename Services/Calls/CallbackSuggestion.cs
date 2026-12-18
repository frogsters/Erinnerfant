using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>Why a callback is suggested (issue #153).</summary>
public enum CallbackReason
{
    /// <summary>The user called, but the other person did not answer.</summary>
    OutgoingUnanswered,

    /// <summary>The other person called, but the user did not answer.</summary>
    Missed
}

/// <summary>A suggested callback to one person (issue #153).</summary>
/// <param name="PersonKey">Stable key of the person, used in the card's source key.</param>
/// <param name="Trigger">The unanswered or missed call that caused the suggestion.</param>
/// <param name="Reason">Why the callback is suggested.</param>
public sealed record CallbackSuggestion(string PersonKey, CallRecord Trigger, CallbackReason Reason);

/// <summary>
/// Decides which callbacks to suggest (issue #153): for every person, the latest missed incoming call or unanswered
/// outgoing call within the suggestion window, unless a conversation with that person followed it.
/// </summary>
public static class CallbackPlanner
{
    /// <summary>Missed and unanswered calls older than this no longer lead to a suggestion.</summary>
    public static readonly TimeSpan SuggestionWindow = TimeSpan.FromHours(24);

    /// <summary>Plans the callback suggestions from the recorded calls.</summary>
    /// <param name="calls">The recorded calls, in any order.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <param name="shortCallSeconds">Answered calls shorter than this are not real conversations and do not withdraw a suggestion.</param>
    public static IReadOnlyList<CallbackSuggestion> Plan(
        IEnumerable<CallRecord> calls,
        DateTime nowUtc,
        int shortCallSeconds = CallRules.ShortCallThresholdSeconds)
    {
        ArgumentNullException.ThrowIfNull(calls);
        var result = new List<CallbackSuggestion>();
        foreach (var group in calls.Where(c => !c.IsExcludedFromScoring).GroupBy(PersonKey))
        {
            var ordered = group.OrderBy(c => c.TimestampUtc).ToList();
            var trigger = ordered.LastOrDefault(c => ReasonOf(c) is not null);
            if (trigger is null || nowUtc - trigger.TimestampUtc > SuggestionWindow)
            {
                continue;
            }

            var talkedLater = ordered.Any(c =>
                c.TimestampUtc > trigger.TimestampUtc && CallRules.IsRealConversation(c, shortCallSeconds));
            if (!talkedLater)
            {
                result.Add(new CallbackSuggestion(group.Key, trigger, ReasonOf(trigger)!.Value));
            }
        }

        return result;
    }

    /// <summary>
    /// Gets the reason a call suggests a callback, or <c>null</c> if it does not. Blocked calls and calls silenced by
    /// call screening or spam filtering never suggest a callback (issue #155).
    /// </summary>
    public static CallbackReason? ReasonOf(CallRecord call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (call.Direction == CallDirection.Blocked || call.IsScreeningSilenced)
        {
            return null;
        }

        return CallRules.GetOutcome(call) switch
        {
            CallOutcome.OutgoingUnanswered => CallbackReason.OutgoingUnanswered,
            CallOutcome.Missed => CallbackReason.Missed,
            _ => null
        };
    }

    /// <summary>Gets a stable key of the person of a call: the person, else the number, else the contact name.</summary>
    public static string PersonKey(CallRecord call)
    {
        ArgumentNullException.ThrowIfNull(call);
        if (call.PersonId is { } personId)
        {
            return "person:" + personId.ToString("N");
        }

        if (Contacts.PhoneNumberMatcher.GetMatchKey(call.PhoneNumber) is { } key)
        {
            return "number:" + key;
        }

        return "name:" + (call.ContactName?.Trim().ToUpperInvariant() ?? string.Empty);
    }
}
