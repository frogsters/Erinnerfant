using System.Globalization;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps <see cref="DashboardWidgetSettings"/> to and from stored key/value pairs. Missing or invalid values fall back
/// to the defaults, so a fresh installation shows the automatic choice of contacts and places in the grid layout.
/// </summary>
public static class DashboardWidgetSettingsStorage
{
    /// <summary>Key of <see cref="DashboardWidgetSettings.ContactsLayout"/>.</summary>
    public const string ContactsLayoutKey = "dashboard.contactsLayout";

    /// <summary>Key of <see cref="DashboardWidgetSettings.PlacesLayout"/>.</summary>
    public const string PlacesLayoutKey = "dashboard.placesLayout";

    /// <summary>Key of <see cref="DashboardWidgetSettings.ListsLayout"/>.</summary>
    public const string ListsLayoutKey = "dashboard.listsLayout";

    /// <summary>Key of <see cref="DashboardWidgetSettings.SelectedContactIds"/>.</summary>
    public const string ContactIdsKey = "dashboard.contactIds";

    /// <summary>Key of <see cref="DashboardWidgetSettings.SelectedPlaceIds"/>.</summary>
    public const string PlaceIdsKey = "dashboard.placeIds";

    private const char Separator = ',';

    private static readonly DashboardWidgetSettings Defaults = new();

    /// <summary>Gets the values to store for <paramref name="settings"/>.</summary>
    public static IReadOnlyDictionary<string, string> ToStoredValues(DashboardWidgetSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return new Dictionary<string, string>
        {
            [ContactsLayoutKey] = SettingsValueParser.ToStoredValue(settings.ContactsLayout),
            [PlacesLayoutKey] = SettingsValueParser.ToStoredValue(settings.PlacesLayout),
            [ListsLayoutKey] = SettingsValueParser.ToStoredValue(settings.ListsLayout),
            [ContactIdsKey] = ToStoredIds(settings.SelectedContactIds),
            [PlaceIdsKey] = ToStoredIds(settings.SelectedPlaceIds)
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
            ContactsLayout = ReadLayout(read, ContactsLayoutKey, Defaults.ContactsLayout, logger),
            PlacesLayout = ReadLayout(read, PlacesLayoutKey, Defaults.PlacesLayout, logger),
            ListsLayout = ReadLayout(read, ListsLayoutKey, Defaults.ListsLayout, logger),
            SelectedContactIds = ReadIds(read, ContactIdsKey, logger),
            SelectedPlaceIds = ReadIds(read, PlaceIdsKey, logger)
        };
    }

    private static string ToStoredIds(IReadOnlySet<Guid> ids) =>
        string.Join(Separator, ids.Order().Select(id => id.ToString("D", CultureInfo.InvariantCulture)));

    private static DashboardWidgetLayout ReadLayout(Func<string, string?> read, string key, DashboardWidgetLayout fallback, ILogger logger)
    {
        var stored = read(key);
        if (stored is null)
        {
            return fallback;
        }

        if (SettingsValueParser.TryParse(stored, out DashboardWidgetLayout layout))
        {
            return layout;
        }

        logger.LogWarning("Invalid stored value '{Value}' for {Key}; using {Fallback}", stored, key, fallback);
        return fallback;
    }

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
