using Erinnerfant.Resources;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Curated Material icon glyphs and senior-friendly high-contrast badge colors for start-page
/// app and URL shortcuts (issue #160). Every accent color has ≥ 4.5:1 contrast with white glyphs.
/// </summary>
public static class ShortcutIconPalette
{
    /// <summary>Default badge color hex when none is specified.</summary>
    public const string DefaultAccentHex = "#1D5BBF";

    /// <summary>Curated Material icon choices for URL shortcuts.</summary>
    public static IReadOnlyList<ShortcutGlyphOption> Glyphs { get; } =
    [
        new("web", Icons.Public, "Webseite"),
        new("link", Icons.Link, "Link"),
        new("news", Icons.RssFeed, "Nachrichten"),
        new("weather", Icons.WbSunny, "Wetter"),
        new("bookmark", Icons.Bookmark, "Lesezeichen"),
        new("star", Icons.Star, "Favorit"),
        new("heart", Icons.Heart, "Herz"),
        new("home", Icons.Home, "Zuhause"),
        new("shop", Icons.ListShopping, "Einkauf"),
        new("doctor", Icons.Doctor, "Gesundheit"),
        new("play", Icons.PlayCircle, "Medien"),
        new("car", Icons.Car, "Unterwegs"),
    ];

    /// <summary>High-contrast badge background colors (all ≥ 4.5:1 against white).</summary>
    public static IReadOnlyList<ShortcutColorOption> Colors { get; } =
    [
        new("#1D5BBF", "Blau"),
        new("#0F766E", "Petrol"),
        new("#2E7D32", "Grün"),
        new("#B45309", "Bernstein"),
        new("#C2410C", "Orange"),
        new("#B91C1C", "Rot"),
        new("#6D28D9", "Violett"),
        new("#334155", "Schiefer"),
    ];

    /// <summary>Returns a distinct, recognizable accent color for each internal Erinnerfant area.</summary>
    public static string ColorForInternalApp(string? targetAppKey) =>
        (targetAppKey ?? string.Empty).ToLowerInvariant() switch
        {
            "phone" => "#2E7D32",
            "contacts" => "#1D5BBF",
            "clock" => "#334155",
            "diary" => "#6D28D9",
            "tasks" => "#0F766E",
            "appointments" => "#1D5BBF",
            "lists" => "#B45309",
            "places" => "#0F766E",
            "galleries" => "#C2410C",
            "games" => "#6D28D9",
            "news" => "#B91C1C",
            "note" => "#B45309",
            _ => DefaultAccentHex
        };

    /// <summary>Normalizes a hex color string to one of the palette colors or a valid 6-digit hex color.</summary>
    public static string NormalizeColorHex(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return DefaultAccentHex;
        }

        var trimmed = hex.Trim();
        if (trimmed.Length == 7 && trimmed[0] == '#' && trimmed.Skip(1).All(Uri.IsHexDigit))
        {
            return trimmed.ToUpperInvariant();
        }

        return DefaultAccentHex;
    }
}

/// <summary>One selectable Material icon glyph in the URL shortcut editor.</summary>
public sealed record ShortcutGlyphOption(string Key, string Glyph, string Label);

/// <summary>One selectable accent color in the URL shortcut editor.</summary>
public sealed record ShortcutColorOption(string Hex, string Label);
