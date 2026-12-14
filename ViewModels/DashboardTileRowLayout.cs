namespace Erinnerfant.ViewModels;

/// <summary>
/// Arranges the tiles of a start page grid in rows, with an optional closing tile that is always the very last one
/// (issue #98): it follows the other tiles, or, if the last row is full, stands alone in the rightmost column of a new row.
/// </summary>
public static class DashboardTileRowLayout
{
    /// <summary>One row of tiles.</summary>
    /// <typeparam name="T">The tile type.</typeparam>
    /// <param name="Tiles">The tiles from left to right.</param>
    /// <param name="FirstColumn">The column of the first tile, counted from 0.</param>
    public readonly record struct Row<T>(IReadOnlyList<T> Tiles, int FirstColumn);

    /// <summary>Splits <paramref name="tiles"/> and the optional <paramref name="closingTile"/> into rows of <paramref name="columns"/>.</summary>
    /// <param name="tiles">The tiles in their display order.</param>
    /// <param name="closingTile">The tile that must come last whatever the order of <paramref name="tiles"/>, or <c>null</c>.</param>
    /// <param name="columns">The number of columns; values below one count as one.</param>
    public static IReadOnlyList<Row<T>> Arrange<T>(IReadOnlyList<T> tiles, T? closingTile, int columns)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(tiles);
        var width = Math.Max(1, columns);
        var rows = tiles.Chunk(width).Select(chunk => new Row<T>(chunk, 0)).ToList();
        if (closingTile is null)
        {
            return rows;
        }

        if (rows.Count > 0 && rows[^1].Tiles.Count < width)
        {
            rows[^1] = new Row<T>([.. rows[^1].Tiles, closingTile], 0);
        }
        else
        {
            rows.Add(new Row<T>([closingTile], width - 1));
        }

        return rows;
    }
}
