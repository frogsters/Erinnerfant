using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="IDashboardSectionOrderService"/> storing the order in the platform preferences (issue #72).
/// </summary>
public sealed class PreferencesDashboardSectionOrderService : DashboardSectionOrderService
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesDashboardSectionOrderService"/> class.
    /// </summary>
    public PreferencesDashboardSectionOrderService(IPreferences preferences, ILogger<PreferencesDashboardSectionOrderService> logger)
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
