namespace Erinnerfant.Services.Photos;

/// <summary>
/// The photos bundled with the app below <c>Resources/Raw</c> (issue #34): ten high-resolution placeholder scenes
/// filling in for missing own photos, and ten comic portraits of clearly fictional characters filling in for missing
/// contact photos. <c>tools/prepare_placeholder_photos.py</c> and <c>tools/generate_comic_portraits.py</c> build them.
/// </summary>
public static class BundledPhotos
{
    /// <summary>The side length in pixels of every placeholder scene.</summary>
    public const int PlaceholderSide = 1024;

    /// <summary>Gets the placeholder scenes, the three original puzzle photos first.</summary>
    public static IReadOnlyList<string> PlaceholderPhotos { get; } =
    [
        "games/puzzle_garden.jpg",
        "games/puzzle_lake.jpg",
        "games/puzzle_market.jpg",
        "games/puzzle_sunflowers.jpg",
        "games/puzzle_vineyard.jpg",
        "games/puzzle_harbor.jpg",
        "games/puzzle_winter.jpg",
        "games/puzzle_balloons.jpg",
        "games/puzzle_orchard.jpg",
        "games/puzzle_kitchen.jpg"
    ];

    /// <summary>Gets the comic portraits with the fictional names they are shown with.</summary>
    public static IReadOnlyList<BundledPortrait> ComicPortraits { get; } =
    [
        new("contacts/contact_hugo.png", "Hugo"),
        new("contacts/contact_frieda.png", "Frieda"),
        new("contacts/contact_otto.png", "Otto"),
        new("contacts/contact_klara.png", "Klara"),
        new("contacts/contact_bruno.png", "Bruno"),
        new("contacts/contact_grete.png", "Grete"),
        new("contacts/contact_franz.png", "Franz"),
        new("contacts/contact_berta.png", "Berta"),
        new("contacts/contact_emil.png", "Emil"),
        new("contacts/contact_lotte.png", "Lotte")
    ];
}

/// <summary>A bundled comic portrait of a fictional character.</summary>
/// <param name="Source">The app package asset name.</param>
/// <param name="DisplayName">The fictional name shown with the portrait.</param>
public sealed record BundledPortrait(string Source, string DisplayName);
