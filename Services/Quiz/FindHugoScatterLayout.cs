namespace Erinnerfant.Services.Quiz;

/// <summary>The place of one scattered coaster: its top-left corner and its diameter, in the same units as the table.</summary>
/// <param name="X">The left edge.</param>
/// <param name="Y">The top edge.</param>
/// <param name="Diameter">The diameter of the coaster.</param>
public readonly record struct ScatteredCoaster(double X, double Y, double Diameter)
{
    /// <summary>Gets the horizontal center.</summary>
    public double CenterX => X + (Diameter / 2);

    /// <summary>Gets the vertical center.</summary>
    public double CenterY => Y + (Diameter / 2);
}

/// <summary>
/// Places the round coasters of the scattered "Finde Hugo" levels freely on the table (issue #28). The placement is
/// deterministic for a seed, so a continued game shows the same coasters in the same places. Every coaster lies fully
/// inside the table and no two coasters come closer than the minimum gap. Seeded dart throwing tries random places
/// first; when the table is too dense for it, a jittered grid that is collision-free by construction is used instead,
/// so the placement always succeeds.
/// </summary>
public static class FindHugoScatterLayout
{
    /// <summary>The smallest gap between two coasters.</summary>
    public const double MinGap = 6;

    /// <summary>The smallest distance between a coaster and the edge of the table.</summary>
    public const double Padding = 4;

    /// <summary>The scattered coasters start a little smaller than grid coasters, so they have room to scatter.</summary>
    private const double GridShare = 0.86;

    private const int AttemptsPerCoaster = 300;
    private const double ShrinkStep = 0.96;
    private const int ShrinkSteps = 12;

    /// <summary>Places <paramref name="count"/> coasters on a table of <paramref name="width"/> × <paramref name="height"/>.</summary>
    /// <param name="width">The width of the table.</param>
    /// <param name="height">The height of the table.</param>
    /// <param name="count">The number of coasters.</param>
    /// <param name="columns">The columns of the level's grid, used for the coaster size and the fallback.</param>
    /// <param name="rows">The rows of the level's grid, used for the coaster size and the fallback.</param>
    /// <param name="seed">The seed of the round.</param>
    /// <returns>The coasters in card order.</returns>
    public static IReadOnlyList<ScatteredCoaster> Place(double width, double height, int count, int columns, int rows, int seed)
    {
        if (count <= 0 || !IsUsable(width) || !IsUsable(height))
        {
            return [];
        }

        columns = Math.Max(1, columns);
        rows = Math.Max(1, rows);
        var cell = Math.Min(
            (width - ((columns - 1) * MinGap)) / columns,
            (height - ((rows - 1) * MinGap)) / rows);
        var diameter = Math.Max(1, Math.Min(cell * GridShare, Math.Min(width, height) - (2 * Padding)));

        for (var step = 0; step <= ShrinkSteps; step++)
        {
            if (TryDartThrowing(width, height, count, diameter, seed, out var placed))
            {
                return placed;
            }

            diameter *= ShrinkStep;
        }

        return JitteredGrid(width, height, count, columns, rows, diameter, seed);
    }

    private static bool TryDartThrowing(double width, double height, int count, double diameter, int seed, out List<ScatteredCoaster> placed)
    {
        var random = new DeterministicRandom(seed);
        var radius = diameter / 2;
        var minX = radius + Padding;
        var maxX = width - radius - Padding;
        var minY = radius + Padding;
        var maxY = height - radius - Padding;
        placed = [];
        if (maxX < minX || maxY < minY)
        {
            return false;
        }

        var minDistance = diameter + MinGap;
        for (var i = 0; i < count; i++)
        {
            var found = false;
            for (var attempt = 0; attempt < AttemptsPerCoaster && !found; attempt++)
            {
                var x = minX + (NextUnit(random) * (maxX - minX));
                var y = minY + (NextUnit(random) * (maxY - minY));
                found = placed.All(c => Distance(c.CenterX, c.CenterY, x, y) >= minDistance);
                if (found)
                {
                    placed.Add(new ScatteredCoaster(x - radius, y - radius, diameter));
                }
            }

            if (!found)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Places the coasters on a grid whose cells are at least <c>diameter + MinGap</c> apart and moves each one a
    /// little inside its cell, never far enough to touch a neighbor or leave the table.
    /// </summary>
    private static List<ScatteredCoaster> JitteredGrid(double width, double height, int count, int columns, int rows, double diameter, int seed)
    {
        var random = new DeterministicRandom(unchecked(seed * 31) + 17);
        rows = Math.Max(rows, (int)Math.Ceiling(count / (double)columns));
        var cellWidth = width / columns;
        var cellHeight = height / rows;
        diameter = Math.Max(1, Math.Min(diameter, Math.Min(cellWidth, cellHeight) - MinGap));
        var radius = diameter / 2;
        var jitterX = Math.Max(0, Math.Min((cellWidth - diameter - MinGap) / 2, (cellWidth / 2) - radius - Padding));
        var jitterY = Math.Max(0, Math.Min((cellHeight - diameter - MinGap) / 2, (cellHeight / 2) - radius - Padding));
        var placed = new List<ScatteredCoaster>(count);
        for (var i = 0; i < count; i++)
        {
            var centerX = (((i % columns) + 0.5) * cellWidth) + (((NextUnit(random) * 2) - 1) * jitterX);
            var centerY = (((i / columns) + 0.5) * cellHeight) + (((NextUnit(random) * 2) - 1) * jitterY);
            centerX = Math.Clamp(centerX, radius + Padding, Math.Max(radius + Padding, width - radius - Padding));
            centerY = Math.Clamp(centerY, radius + Padding, Math.Max(radius + Padding, height - radius - Padding));
            placed.Add(new ScatteredCoaster(centerX - radius, centerY - radius, diameter));
        }

        return placed;
    }

    private static double NextUnit(DeterministicRandom random) => random.Next(1_000_000) / 1_000_000d;

    private static double Distance(double x1, double y1, double x2, double y2) => Math.Sqrt(((x1 - x2) * (x1 - x2)) + ((y1 - y2) * (y1 - y2)));

    private static bool IsUsable(double value) => !double.IsNaN(value) && !double.IsInfinity(value) && value > 0;
}
