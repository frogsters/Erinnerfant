using System.Text.Json;

namespace Erinnerfant.Models.HomeWidgets;

/// <summary>
/// Versioned configuration of the favorite contacts widget (issues #96, #149).
/// </summary>
public sealed record FavoritesWidgetConfig
{
    /// <summary>Gets the schema version.</summary>
    public int ConfigVersion { get; init; } = 1;

    /// <summary>
    /// Gets a value indicating whether the caregiver sorted the favorite contacts manually.
    /// When <c>false</c>, the automatic order (heart, star, last call, name) applies.
    /// </summary>
    public bool ManualOrder { get; init; }

    /// <summary>Gets the manually ordered contact identifiers when <see cref="ManualOrder"/> is <c>true</c>.</summary>
    public List<Guid> OrderedContactIds { get; init; } = new();

    /// <summary>Gets a value indicating whether the trailing phone dial tile is shown.</summary>
    public bool ShowPhoneTile { get; init; }
}

/// <summary>
/// Versioned configuration of an internal-app icon widget (issue #149, kiosk app-icon replacement).
/// </summary>
public sealed record IconWidgetConfig
{
    /// <summary>Gets the schema version.</summary>
    public int ConfigVersion { get; init; } = 1;

    /// <summary>Gets the target internal app key (for example <c>phone</c>, <c>clock</c>, <c>diary</c>).</summary>
    public string TargetAppKey { get; init; } = "phone";
}

/// <summary>
/// Versioned configuration for a single-list widget (issue #149).
/// </summary>
public sealed record SingleListWidgetConfig
{
    /// <summary>Gets the schema version.</summary>
    public int ConfigVersion { get; init; } = 1;

    /// <summary>Gets the identifier of the chosen list, or <c>null</c> to show the first open list.</summary>
    public Guid? ListId { get; init; }
}

/// <summary>
/// Versioned configuration for a single-gallery widget (issue #149).
/// </summary>
public sealed record SingleGalleryWidgetConfig
{
    /// <summary>Gets the schema version.</summary>
    public int ConfigVersion { get; init; } = 1;

    /// <summary>Gets the identifier of the chosen gallery, or <c>null</c> to show the first gallery.</summary>
    public Guid? GalleryId { get; init; }
}

/// <summary>
/// Versioned configuration for a game-launcher widget (issue #149).
/// </summary>
public sealed record GameLaunchWidgetConfig
{
    /// <summary>Gets the schema version.</summary>
    public int ConfigVersion { get; init; } = 1;

    /// <summary>Gets the chosen game key, or <c>null</c> / empty for a random game.</summary>
    public string? GameKey { get; init; }
}

/// <summary>
/// Versioned configuration for widgets that display a configurable number of items (issue #149).
/// </summary>
public sealed record ItemCountWidgetConfig
{
    /// <summary>Gets the schema version.</summary>
    public int ConfigVersion { get; init; } = 1;

    /// <summary>Gets the maximum number of items to display (1 to 5).</summary>
    public int MaxItems { get; init; } = 3;
}

/// <summary>
/// Safe JSON serializer for <see cref="HomeWidgetInstance.ConfigJson"/>.
/// </summary>
public static class HomeWidgetConfigSerializer
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = false
    };

    /// <summary>Serializes a widget configuration record into JSON.</summary>
    public static string Serialize<T>(T config)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(config);
        return JsonSerializer.Serialize(config, Options);
    }

    /// <summary>
    /// Deserializes <paramref name="json"/> into <typeparamref name="T"/>, returning a fresh default instance
    /// when <paramref name="json"/> is empty or malformed.
    /// </summary>
    public static T Deserialize<T>(string? json)
        where T : class, new()
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new T();
        }

        try
        {
            return JsonSerializer.Deserialize<T>(json, Options) ?? new T();
        }
        catch (JsonException)
        {
            return new T();
        }
    }
}
