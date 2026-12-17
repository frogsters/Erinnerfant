namespace Erinnerfant.Services.Calls;

/// <summary>
/// Persists the <see cref="MissedCallNoticeState"/> (issue #116): the phone state may arrive in a process without the start
/// page, so the detected missed calls must survive it.
/// </summary>
public interface IMissedCallNoticeStore
{
    /// <summary>Gets the saved state; <see cref="MissedCallNoticeState.Empty"/> if there is none or it is unreadable.</summary>
    MissedCallNoticeState Load();

    /// <summary>Saves the state.</summary>
    void Save(MissedCallNoticeState state);
}
