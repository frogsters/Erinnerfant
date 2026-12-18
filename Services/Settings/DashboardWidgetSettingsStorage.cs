using System.Globalization;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps <see cref="DashboardWidgetSettings"/> to and from stored key/value pairs. Missing or invalid values fall back
/// to the defaults, so a fresh installation shows the automatic choice of contacts and places. The list or grid choice
/// of earlier versions (<c>dashboard.contactsLayout</c>, <c>dashboard.placesLayout</c>, <c>dashboard.listsLayout</c>)
/// is neither written nor read any more: the arrangement follows the text size (issue #42), so stored values of
/// updated installations stay in the preferences unused and the widgets show in the grid.
/// </summary>
public static class DashboardWidgetSettingsStorage
{
    /// <summary>Key of <see cref="DashboardWidgetSettings.SelectedContactIds"/>.</summary>
    public const string ContactIdsKey = "dashboard.contactIds";

    /// <summary>Key of <see cref="DashboardWidgetSettings.SelectedPlaceIds"/>.</summary>
    public const string PlaceIdsKey = "dashboard.placeIds";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ShowPhoneTile"/>.</summary>
    public const string ShowPhoneTileKey = "dashboard.showPhoneTile";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ShowAppointmentsWidget"/>.</summary>
    public const string ShowAppointmentsWidgetKey = "dashboard.showAppointments";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ShowListsSection"/>.</summary>
    public const string ShowListsSectionKey = "dashboard.showLists";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ShowPlacesSection"/>.</summary>
    public const string ShowPlacesSectionKey = "dashboard.showPlaces";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ShowGalleryWidget"/> (issue #128).</summary>
    public const string ShowGalleryWidgetKey = "dashboard.showGalleryPhotos";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ContactFavoritesMigrated"/> (added with the favorites of issue #119).</summary>
    public const string ContactFavoritesMigratedKey = "dashboard.contactFavoritesMigrated";

    private const char Separator = ',';

    private static readonly DashboardWidgetSettings Defaults = new();

    /// <summary>Gets the values to store for <paramref name="settings"/>.</summary>
    public static IReadOnlyDictionary<string, string> ToStoredValues(DashboardWidgetSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new Dictionary<string, string>
        {
            [ContactIdsKey] = ToStoredIds(settings.SelectedContactIds),
            [PlaceIdsKey] = ToStoredIds(settings.SelectedPlaceIds),
            [ShowPhoneTileKey] = SettingsValueParser.ToStoredValue(settings.ShowPhoneTile),
            [ShowAppointmentsWidgetKey] = SettingsValueParser.ToStoredValue(settings.ShowAppointmentsWidget),
            [ShowListsSectionKey] = SettingsValueParser.ToStoredValue(settings.ShowListsSection),
            [ShowPlacesSectionKey] = SettingsValueParser.ToStoredValue(settings.ShowPlacesSection),
            [ShowGalleryWidgetKey] = SettingsValueParser.ToStoredValue(settings.ShowGalleryWidget),
            [ContactFavoritesMigratedKey] = SettingsValueParser.ToStoredValue(settings.ContactFavoritesMigrated)
        };
    }

    /// <summary>Reads settings from stored values.</summary>
    /// <param name="read">Returns the stored value of a key, or <c>null</c> if none is stored.</param>
    /// <param name="logger">Receives a warning for every invalid stored value.</param>
    public static DashboardWidgetSettings FromStoredValues(Func<string, string?> read, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(logger);

        return new DashboardWidgetSettings
        {
            SelectedContactIds = ReadIds(read, ContactIdsKey, logger),
            SelectedPlaceIds = ReadIds(read, PlaceIdsKey, logger),
            ShowPhoneTile = ReadFlag(read, ShowPhoneTileKey, Defaults.ShowPhoneTile, logger),
            ShowAppointmentsWidget = ReadFlag(read, ShowAppointmentsWidgetKey, Defaults.ShowAppointmentsWidget, logger),
            ShowListsSection = ReadFlag(read, ShowListsSectionKey, Defaults.ShowListsSection, logger),
            ShowPlacesSection = ReadFlag(read, ShowPlacesSectionKey, Defaults.ShowPlacesSection, logger),
            ShowGalleryWidget = ReadFlag(read, ShowGalleryWidgetKey, Defaults.ShowGalleryWidget, logger),
            ContactFavoritesMigrated = ReadFlag(read, ContactFavoritesMigratedKey, Defaults.ContactFavoritesMigrated, logger)
        };
    }

    private static bool ReadFlag(Func<string, string?> read, string key, bool fallback, ILogger logger)
    {
        var stored = read(key);
        if (stored is null)
        {
            return fallback;
        }

        if (SettingsValueParser.TryParseFlag(stored, out var value))
        {
            return value;
        }

        logger.LogWarning("Invalid stored value '{Value}' for {Key}; using {Fallback}", stored, key, fallback);
        return fallback;
    }

    private static string ToStoredIds(IReadOnlySet<Guid> ids) =>
        string.Join(Separator, ids.Order().Select(id => id.ToString("D", CultureInfo.InvariantCulture)));

    private static HashSet<Guid> ReadIds(Func<string, string?> read, string key, ILogger logger)
    {
        var ids = new HashSet<Guid>();
        var stored = read(key);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return ids;
        }

        foreach (var part in stored.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (Guid.TryParse(part, out var id))
            {
                ids.Add(id);
            }
            else
            {
                logger.LogWarning("Ignoring invalid id '{Value}' stored for {Key}", part, key);
            }
        }

        return ids;
    }
}
