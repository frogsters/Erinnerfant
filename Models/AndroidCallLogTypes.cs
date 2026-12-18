namespace Erinnerfant.Models;

/// <summary>
/// Maps the <c>CallLog.Calls.TYPE</c> values of Android to <see cref="CallDirection"/> (issue #153).
/// </summary>
public static class AndroidCallLogTypes
{
    /// <summary>An incoming call that was answered.</summary>
    public const int Incoming = 1;

    /// <summary>An outgoing call; its duration is <c>0</c> if the other person did not answer.</summary>
    public const int Outgoing = 2;

    /// <summary>An incoming call that was not answered.</summary>
    public const int Missed = 3;

    /// <summary>An incoming call the user declined.</summary>
    public const int Rejected = 5;

    /// <summary>An incoming call answered on another device.</summary>
    public const int AnsweredExternally = 7;

    /// <summary>A call blocked by the device.</summary>
    public const int Blocked = 6;

    /// <summary>
    /// <c>CallLog.Calls.MISSED_REASON_*</c>: the incoming call was silenced by a call screening service or spam filter
    /// (bit <c>USER_MISSED_CALL_SCREENING_SERVICE_SILENCED</c>, API 31).
    /// </summary>
    public const long MissedReasonScreeningSilenced = 1L << 21;

    /// <summary>Maps an Android call type; voicemail, blocked and unknown types become <see cref="CallDirection.Unknown"/>.</summary>
    /// <summary>Gets a value indicating whether a missed reason marks a call silenced by call screening or spam filtering.</summary>
    public static bool IsScreeningSilenced(long missedReason) => (missedReason & MissedReasonScreeningSilenced) != 0;

    /// <summary>Maps an Android call type; voicemail and unknown types become <see cref="CallDirection.Unknown"/>.</summary>
    public static CallDirection ToDirection(int callType) => callType switch
    {
        Incoming or AnsweredExternally => CallDirection.Incoming,
        Outgoing => CallDirection.Outgoing,
        Missed => CallDirection.Missed,
        Rejected => CallDirection.Rejected,
        Blocked => CallDirection.Blocked,
        _ => CallDirection.Unknown
    };
}
