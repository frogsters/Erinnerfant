using System.Globalization;
using Erinnerfant.Services.Knowledge;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="IKnowledgeStateStore"/> backed by platform preferences (issue #139).
/// </summary>
public sealed class PreferencesKnowledgeStateStore : IKnowledgeStateStore
{
    private const string LastCleanupKey = "knowledge.lastCleanupUtc";
    private const string BackfillCompletedKey = "knowledge.backfillCompleted";

    private readonly IPreferences _preferences;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesKnowledgeStateStore"/> class.
    /// </summary>
    public PreferencesKnowledgeStateStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public DateTime? LastCleanupUtc
    {
        get => DateTime.TryParseExact(
            _preferences.Get<string?>(LastCleanupKey, null),
            "O",
            CultureInfo.InvariantCulture,
            DateTimeStyles.RoundtripKind,
            out var parsed)
            ? parsed.ToUniversalTime()
            : null;
        set
        {
            if (value is { } dt)
            {
                _preferences.Set(LastCleanupKey, dt.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture));
            }
            else
            {
                _preferences.Remove(LastCleanupKey);
            }
        }
    }

    /// <inheritdoc />
    public bool IsBackfillCompleted
    {
        get => _preferences.Get(BackfillCompletedKey, false);
        set => _preferences.Set(BackfillCompletedKey, value);
    }
}
