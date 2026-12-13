using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls.Maui;

/// <summary><see cref="ICallTrackingStore"/> in the platform preferences as JSON (issue #69).</summary>
public sealed class PreferencesCallTrackingStore : ICallTrackingStore
{
    private const string SessionKey = "calls.session";
    private const string HistoryKey = "calls.history";

    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesCallTrackingStore"/> class.
    /// </summary>
    public PreferencesCallTrackingStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public CallSession? LoadSession() => CallTrackingSerializer.DeserializeSession(_preferences.Get<string?>(SessionKey, null));

    /// <inheritdoc />
    public void SaveSession(CallSession? session)
    {
        if (session is null)
        {
            _preferences.Remove(SessionKey);
        }
        else
        {
            _preferences.Set(SessionKey, CallTrackingSerializer.Serialize(session));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<CallLogEntry> LoadHistory() => CallTrackingSerializer.DeserializeHistory(_preferences.Get<string?>(HistoryKey, null));

    /// <inheritdoc />
    public void SaveHistory(IReadOnlyList<CallLogEntry> calls) => _preferences.Set(HistoryKey, CallTrackingSerializer.Serialize(calls));
}
