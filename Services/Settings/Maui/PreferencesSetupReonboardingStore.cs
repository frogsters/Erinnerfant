namespace Erinnerfant.Services.Settings.Maui;

/// <summary><see cref="ISetupReonboardingStore"/> backed by MAUI <see cref="IPreferences"/> (issue #129).</summary>
public sealed class PreferencesSetupReonboardingStore : ISetupReonboardingStore
{
    /// <summary>Preference key of the completed re-onboarding version.</summary>
    public const string VersionKey = "setup.reonboardingVersion";

    private readonly IPreferences _preferences;

    /// <summary>Initializes a new instance of the <see cref="PreferencesSetupReonboardingStore"/> class.</summary>
    public PreferencesSetupReonboardingStore(IPreferences preferences)
    {
        _preferences = preferences;
    }

    /// <inheritdoc />
    public int CompletedVersion => _preferences.Get(VersionKey, 0);

    /// <inheritdoc />
    public void MarkCompleted() =>
        _preferences.Set(VersionKey, Math.Max(CompletedVersion, ISetupReonboardingStore.CurrentVersion));
}
