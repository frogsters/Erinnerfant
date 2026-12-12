namespace Erinnerfant.Services.Theming;

/// <summary>
/// Remembers the tile size last applied from a column width, so that the size handler of a grid tile only writes size
/// requests when the computed size really changes (issue #54). Each write of a size request starts another layout pass;
/// repeating the same values on every size notification made the tiles of the start page jitter.
/// </summary>
public sealed class ColumnTileSizeTracker
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ColumnTileSizeTracker"/> class.
    /// </summary>
    /// <param name="applied">The size the tile already shows, e.g. the last size of a sibling tile; <c>null</c> if none.</param>
    public ColumnTileSizeTracker(ContactTileSize? applied = null)
    {
        Applied = applied;
    }

    /// <summary>Gets the size last applied, or <c>null</c> before the first real width.</summary>
    public ContactTileSize? Applied { get; private set; }

    /// <summary>
    /// Computes the size for <paramref name="columnWidth"/> and reports whether it has to be applied: never for a width that
    /// is not laid out yet (zero, negative or not a number), and never for the size already applied.
    /// </summary>
    /// <param name="columnWidth">The width of the tile's column.</param>
    /// <param name="size">The size to apply when the method returns <c>true</c>.</param>
    /// <returns><c>true</c> if <paramref name="size"/> differs from the size applied so far.</returns>
    public bool TryUpdate(double columnWidth, out ContactTileSize size)
    {
        size = default;
        if (!double.IsFinite(columnWidth) || columnWidth <= 0)
        {
            return false;
        }

        var next = ContactTileMetrics.ForColumnWidth(columnWidth);
        if (Applied == next)
        {
            return false;
        }

        Applied = next;
        size = next;
        return true;
    }
}
