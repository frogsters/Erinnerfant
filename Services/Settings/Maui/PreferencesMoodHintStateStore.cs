using System.Globalization;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary><see cref="IMoodHintStateStore"/> in the platform preferences.</summary>
public sealed class PreferencesMoodHintStateStore : IMoodHintStateStore
{
    private const string LastPrefix = "moodHint.lastVariant.";
    private const string PreparedPrefix = "moodHint.prepared.";
    private const int None = -1;

    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesMoodHintStateStore"/> class.
    /// </summary>
    public PreferencesMoodHintStateStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public int? GetLastVariant(TamagotchiCategory category) => Read(LastPrefix + category);

    /// <inheritdoc />
    public DateOnly? GetPreparedDay(TamagotchiCategory category)
    {
        var prepared = _preferences.Get(PreparedPrefix + category, string.Empty).Split('|');
        return prepared.Length == 2
            && DateOnly.TryParseExact(prepared[0], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
    }

    /// <inheritdoc />
    public int? GetPreparedVariant(TamagotchiCategory category, DateOnly day)
    {
        var prepared = _preferences.Get(PreparedPrefix + category, string.Empty).Split('|');
        return prepared.Length == 2
            && prepared[0] == Format(day)
            && int.TryParse(prepared[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var variant)
            ? variant
            : null;
    }

    /// <inheritdoc />
    public void SetPreparedVariant(TamagotchiCategory category, DateOnly day, int variant) =>
        _preferences.Set(PreparedPrefix + category, Format(day) + "|" + variant.ToString(CultureInfo.InvariantCulture));

    /// <inheritdoc />
    public void CommitPreparedVariant(TamagotchiCategory category, DateOnly day)
    {
        if (GetPreparedVariant(category, day) is { } variant)
        {
            _preferences.Set(LastPrefix + category, variant);
            _preferences.Remove(PreparedPrefix + category);
        }
    }

    private int? Read(string key)
    {
        var value = _preferences.Get(key, None);
        return value == None ? null : value;
    }

    private static string Format(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
