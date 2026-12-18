using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings.Maui;

/// <summary>
/// <see cref="IDashboardWidgetSettingsService"/> storing values in the platform preferences.
/// </summary>
public sealed class PreferencesDashboardWidgetSettingsService : IDashboardWidgetSettingsService
{
    private readonly IPreferences _preferences;
    private readonly ILogger<PreferencesDashboardWidgetSettingsService> _logger;
    private DashboardWidgetSettings _current;

    /// <summary>
    /// Initializes a new instance of the <see cref="PreferencesDashboardWidgetSettingsService"/> class.
    /// </summary>
    public PreferencesDashboardWidgetSettingsService(IPreferences preferences, ILogger<PreferencesDashboardWidgetSettingsService> logger)
    {
        _preferences = preferences;
        _logger = logger;
        _current = DashboardWidgetSettingsStorage.FromStoredValues(key => _preferences.Get(key, (string?)null), logger);
    }

    /// <inheritdoc />
    public event EventHandler<DashboardWidgetSettings>? Changed;

    /// <inheritdoc />
    public DashboardWidgetSettings Current => _current;

    /// <inheritdoc />
    public void Save(DashboardWidgetSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        foreach (var (key, value) in DashboardWidgetSettingsStorage.ToStoredValues(settings))
        {
            _preferences.Set(key, value);
        }

        _current = settings;
        _logger.LogInformation(
            "Start page widgets saved: {ContactCount} contacts and {PlaceCount} places chosen, phone tile {PhoneTile}, appointments {Appointments}, lists {Lists}, places {Places}, gallery {Gallery}",
            settings.SelectedContactIds.Count,
            settings.SelectedPlaceIds.Count,
            settings.ShowPhoneTile,
            settings.ShowAppointmentsWidget,
            settings.ShowListsSection,
            settings.ShowPlacesSection,
            settings.ShowGalleryWidget);
        Changed?.Invoke(this, settings);
    }
}
