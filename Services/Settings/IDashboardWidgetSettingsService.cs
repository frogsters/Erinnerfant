using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Persists how the widget sections of the start page are presented.
/// </summary>
public interface IDashboardWidgetSettingsService
{
    /// <summary>Gets the current settings.</summary>
    DashboardWidgetSettings Current { get; }

    /// <summary>Raised after new settings have been saved.</summary>
    event EventHandler<DashboardWidgetSettings>? Changed;

    /// <summary>Persists <paramref name="settings"/> and raises <see cref="Changed"/>.</summary>
    void Save(DashboardWidgetSettings settings);
}
