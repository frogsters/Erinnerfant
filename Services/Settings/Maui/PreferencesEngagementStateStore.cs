using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary><see cref="IEngagementStateStore"/> in the platform preferences, as UTC ticks.</summary>
public sealed class PreferencesEngagementStateStore : IEngagementStateStore
{
    private const string LastSeenKey = "engagement.lastSeenUtc";
    private const string LastGreetingKey = "engagement.lastGreetingUtc";

    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesEngagementStateStore"/> class.
    /// </summary>
    public PreferencesEngagementStateStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public DateTimeOffset? LastSeenUtc
    {
        get => Read(LastSeenKey);
        set => Write(LastSeenKey, value);
    }

    /// <inheritdoc />
    public DateTimeOffset? LastGreetingUtc
    {
        get => Read(LastGreetingKey);
        set => Write(LastGreetingKey, value);
    }

    private DateTimeOffset? Read(string key)
    {
        var ticks = _preferences.Get(key, 0L);
        return ticks > 0 ? new DateTimeOffset(ticks, TimeSpan.Zero) : null;
    }

    private void Write(string key, DateTimeOffset? value)
    {
        if (value is null)
        {
            _preferences.Remove(key);
        }
        else
        {
            _preferences.Set(key, value.Value.UtcTicks);
        }
    }
}
