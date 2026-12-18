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

    /// <summary>Maps an Android call type; voicemail, blocked and unknown types become <see cref="CallDirection.Unknown"/>.</summary>
    public static CallDirection ToDirection(int callType) => callType switch
    {
        Incoming or AnsweredExternally => CallDirection.Incoming,
        Outgoing => CallDirection.Outgoing,
        Missed => CallDirection.Missed,
        Rejected => CallDirection.Rejected,
        _ => CallDirection.Unknown
    };
}
