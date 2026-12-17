namespace Erinnerfant.Services.Calls;

/// <summary>
/// What the missed-call hint of the start page remembers across restarts (issue #116): the missed calls Erinnerfant detected
/// itself since the hint was last cleared, and when that was. No numbers and no names.
/// </summary>
/// <param name="MissedAtUtc">When each missed call rang, in UTC, oldest first.</param>
/// <param name="ClearedAtUtc">When the hint was last cleared, in UTC; <c>null</c> if never.</param>
public sealed record MissedCallNoticeState(IReadOnlyList<DateTime> MissedAtUtc, DateTime? ClearedAtUtc)
{
    /// <summary>Gets the state without any missed call.</summary>
    public static MissedCallNoticeState Empty { get; } = new([], null);
}
