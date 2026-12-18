using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="ICapabilityProfileStore"/> backed by MAUI <see cref="IPreferences"/> (issue #129).
/// </summary>
public sealed class PreferencesCapabilityProfileStore : ICapabilityProfileStore
{
    private readonly IPreferences _preferences;
    private CapabilityProfile _current;
    private bool _hasSavedProfile;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesCapabilityProfileStore"/> class.
    /// </summary>
    public PreferencesCapabilityProfileStore(IPreferences preferences)
    {
        _preferences = preferences;
        _current = CapabilityProfileStorage.FromStoredValues(key => _preferences.Get(key, (string?)null));
        _hasSavedProfile = CapabilityProfileStorage.IsSaved(key => _preferences.Get(key, (string?)null));
    }

    /// <inheritdoc />
    public CapabilityProfile Current => _current;

    /// <inheritdoc />
    public bool HasSavedProfile => _hasSavedProfile;

    /// <inheritdoc />
    public void Save(CapabilityProfile profile)
    {
        ArgumentNullException.ThrowIfNull(profile);
        foreach (var (key, value) in CapabilityProfileStorage.ToStoredValues(profile))
        {
            _preferences.Set(key, value);
        }

        _current = profile;
        _hasSavedProfile = true;
    }
}
