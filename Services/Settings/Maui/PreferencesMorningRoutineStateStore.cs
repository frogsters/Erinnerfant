using System.Globalization;
using Erinnerfant.Services.Diary;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary><see cref="IMorningRoutineStateStore"/> in the platform preferences, as <c>yyyy-MM-dd</c>.</summary>
public sealed class PreferencesMorningRoutineStateStore : IMorningRoutineStateStore
{
    private const string LastCompletedKey = "morningRoutine.lastCompletedDay";
    private const string DayFormat = "yyyy-MM-dd";

    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesMorningRoutineStateStore"/> class.
    /// </summary>
    public PreferencesMorningRoutineStateStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public DateOnly? LastCompletedDay
    {
        get => DateOnly.TryParseExact(_preferences.Get<string?>(LastCompletedKey, null), DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
        set
        {
            if (value is { } day)
            {
                _preferences.Set(LastCompletedKey, day.ToString(DayFormat, CultureInfo.InvariantCulture));
            }
            else
            {
                _preferences.Remove(LastCompletedKey);
            }
        }
    }
}
