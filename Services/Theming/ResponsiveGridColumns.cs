using Erinnerfant.Models;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// The number of columns of a tile grid for every text size (issue #41). Larger text gets fewer columns, so tiles keep
/// enough width for their labels instead of wrapping onto many lines.
/// </summary>
/// <param name="ExtraSmall">Columns for <see cref="TextScale.ExtraSmall"/>.</param>
/// <param name="Small">Columns for <see cref="TextScale.Small"/>.</param>
/// <param name="Normal">Columns for <see cref="TextScale.Normal"/>.</param>
/// <param name="Large">Columns for <see cref="TextScale.Large"/>.</param>
/// <param name="ExtraLarge">Columns for <see cref="TextScale.ExtraLarge"/>.</param>
public readonly record struct GridColumnProfile(int ExtraSmall, int Small, int Normal, int Large, int ExtraLarge)
{
    /// <summary>Gets the columns for <paramref name="textScale"/>; an unknown value falls back to <see cref="Normal"/>.</summary>
    public int GetColumns(TextScale textScale) => textScale switch
    {
        TextScale.ExtraSmall => ExtraSmall,
        TextScale.Small => Small,
        TextScale.Large => Large,
        TextScale.ExtraLarge => ExtraLarge,
        _ => Normal
    };
}

/// <summary>
/// Central, reusable mapping from the text size to the column count of grids (issue #41). Every grid picks one of the
/// profiles, so the text-size behavior of all grids is defined in one place.
/// </summary>
public static class ResponsiveGridColumns
{
    /// <summary>Game tiles of the games menu: two per row, one per row for large and very large text.</summary>
    public static GridColumnProfile Games { get; } = new(ExtraSmall: 2, Small: 2, Normal: 2, Large: 1, ExtraLarge: 1);

    /// <summary>
    /// Open list and place widgets on the start page (issue #66): two side by side, one per row for very large text. The
    /// section never uses more columns than it has widgets, so a single widget fills the full width.
    /// </summary>
    public static GridColumnProfile Widgets { get; } = new(ExtraSmall: 2, Small: 2, Normal: 2, Large: 2, ExtraLarge: 1);

    /// <summary>
    /// Round contact avatars on the start page: five per row for very small and small text, four for normal, three for
    /// large and two for very large text. Smaller text never gets fewer columns than larger text.
    /// </summary>
    public static GridColumnProfile Contacts { get; } = new(ExtraSmall: 5, Small: 5, Normal: 4, Large: 3, ExtraLarge: 2);

    /// <summary>
    /// Quick-launch app tiles on the start page (issue #38): exactly the grid rhythm of the contacts, so both sections
    /// line up row by row at every text size.
    /// </summary>
    public static GridColumnProfile Apps => Contacts;
}
