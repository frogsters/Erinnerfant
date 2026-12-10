using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Persists the user's appearance settings.
/// </summary>
public interface ISettingsService
{
    /// <summary>Gets the current settings.</summary>
    AppSettings Current { get; }

    /// <summary>Raised after new settings have been saved.</summary>
    event EventHandler<AppSettings>? Changed;

    /// <summary>Persists <paramref name="settings"/> and raises <see cref="Changed"/> if they differ.</summary>
    void Save(AppSettings settings);
}
