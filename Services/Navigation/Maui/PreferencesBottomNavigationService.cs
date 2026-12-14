using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Navigation.Maui;

/// <summary>
/// <see cref="IBottomNavigationService"/> storing the choice in the platform preferences (issue #98).
/// </summary>
public sealed class PreferencesBottomNavigationService : BottomNavigationService
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesBottomNavigationService"/> class.
    /// </summary>
    public PreferencesBottomNavigationService(IPreferences preferences, ILogger<PreferencesBottomNavigationService> logger)
        : base(
            key => preferences.Get(key, (string?)null),
            (key, value) =>
            {
                if (value is null)
                {
                    preferences.Remove(key);
                }
                else
                {
                    preferences.Set(key, value);
                }
            },
            logger)
    {
    }
}
