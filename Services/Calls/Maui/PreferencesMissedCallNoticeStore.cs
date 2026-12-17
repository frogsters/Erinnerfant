namespace Erinnerfant.Services.Calls.Maui;

/// <summary><see cref="IMissedCallNoticeStore"/> in the platform preferences (issue #116).</summary>
public sealed class PreferencesMissedCallNoticeStore : IMissedCallNoticeStore
{
    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesMissedCallNoticeStore"/> class.
    /// </summary>
    public PreferencesMissedCallNoticeStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public MissedCallNoticeState Load()
    {
        var missed = MissedCallNoticeStorage.FromStoredValue(_preferences.Get<string?>(MissedCallNoticeStorage.MissedKey, null));
        var cleared = MissedCallNoticeStorage.FromStoredValue(_preferences.Get<string?>(MissedCallNoticeStorage.ClearedKey, null));
        return new MissedCallNoticeState(missed, cleared.Count > 0 ? cleared[^1] : null);
    }

    /// <inheritdoc />
    public void Save(MissedCallNoticeState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        _preferences.Set(MissedCallNoticeStorage.MissedKey, MissedCallNoticeStorage.ToStoredValue(state.MissedAtUtc));
        if (state.ClearedAtUtc is { } cleared)
        {
            _preferences.Set(MissedCallNoticeStorage.ClearedKey, MissedCallNoticeStorage.ToStoredValue([cleared]));
        }
        else
        {
            _preferences.Remove(MissedCallNoticeStorage.ClearedKey);
        }
    }
}
