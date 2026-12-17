namespace Erinnerfant.Services.Calls;

/// <summary>
/// The open missed calls behind the hint of the start page (issue #116), counted without the device call log and without
/// numbers or names. Every member is safe to call and never throws.
/// </summary>
/// <remarks>
/// Two sources, both optional: the missed calls Erinnerfant's own call detection sees (phone state ringing → idle, issue #69,
/// for every caller, also unknown and withheld numbers), and, with the notification access, the missed-call notification of the
/// phone app. The hint is cleared by <see cref="Acknowledge"/>, by the next outgoing call, and when the phone app removes its
/// missed-call notification.
/// </remarks>
public interface IMissedCallNoticeService
{
    /// <summary>Gets the number of open missed calls; 0 hides the hint.</summary>
    int Count { get; }

    /// <summary>Raised on any thread after <see cref="Count"/> may have changed.</summary>
    event EventHandler? Changed;

    /// <summary>Records a call that rang and was not answered.</summary>
    /// <param name="rangAtUtc">When it started to ring, in UTC.</param>
    void RecordMissedCall(DateTime rangAtUtc);

    /// <summary>Records an outgoing call, e.g. a call back; it clears the hint.</summary>
    void RecordOutgoingCall();

    /// <summary>Clears the hint because the user opened the call list from it.</summary>
    void Acknowledge();
}
