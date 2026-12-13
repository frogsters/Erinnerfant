namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Keeps the scattered coaster places of one "Finde Hugo" round frozen (issue #58). The table is measured many times
/// while a round is played: turning a coaster or changing the prompt text nudges the height by a few units, and a
/// transient pass can even have no usable size. Re-running <see cref="FindHugoScatterLayout.Place"/> on every pass
/// made a dense table (level 10 and up) jump to completely new places, because the collision-sensitive dart throwing
/// is not stable. The plan places the coasters once and afterwards only scales that placement to the table, so a
/// coaster never moves relative to its neighbors; only a genuinely different table (rotation, split screen) or a
/// different round places them anew.
/// </summary>
public sealed class FindHugoScatterPlan
{
    /// <summary>
    /// The largest relative change of the table size that is still treated as measuring noise and answered by scaling.
    /// </summary>
    public const double ScaleTolerance = 0.12;

    private PlanKey? _key;
    private double _width;
    private double _height;
    private IReadOnlyList<ScatteredCoaster> _places = [];

    /// <summary>Gets a value indicating whether the plan holds a placement.</summary>
    public bool HasPlacement => _key is not null;

    /// <summary>Forgets the placement, so the next request places the coasters anew.</summary>
    public void Reset()
    {
        _key = null;
        _places = [];
    }

    /// <summary>Gets the frozen places for a table; places them only if the round or the table size is new.</summary>
    /// <param name="width">The width of the table; must be usable.</param>
    /// <param name="height">The height of the table; must be usable.</param>
    /// <param name="count">The number of coasters.</param>
    /// <param name="columns">The columns of the level's grid.</param>
    /// <param name="rows">The rows of the level's grid.</param>
    /// <param name="seed">The seed of the round.</param>
    /// <returns>The coasters in card order, empty if there is nothing to place.</returns>
    public IReadOnlyList<ScatteredCoaster> Resolve(double width, double height, int count, int columns, int rows, int seed)
    {
        var key = new PlanKey(count, columns, rows, seed);
        if (_key == key && _places.Count > 0 && IsNoise(width, height))
        {
            return IsSameSize(width, height) ? _places : Scale(width, height);
        }

        _places = FindHugoScatterLayout.Place(width, height, count, columns, rows, seed);
        _key = _places.Count > 0 ? key : null;
        _width = width;
        _height = height;
        return _places;
    }

    /// <summary>
    /// Gets the frozen places as they were placed, or <c>null</c> if nothing was placed yet; for passes without a
    /// usable table size, which must neither place nor move anything.
    /// </summary>
    public IReadOnlyList<ScatteredCoaster>? Current() => _key is null ? null : _places;

    private bool IsNoise(double width, double height) =>
        Math.Abs(width - _width) <= _width * ScaleTolerance && Math.Abs(height - _height) <= _height * ScaleTolerance;

    private bool IsSameSize(double width, double height) =>
        Math.Abs(width - _width) < 0.5 && Math.Abs(height - _height) < 0.5;

    /// <summary>
    /// Scales the placement uniformly by the tighter side, so the coasters stay circles inside the table and keep
    /// their places relative to each other.
    /// </summary>
    private IReadOnlyList<ScatteredCoaster> Scale(double width, double height)
    {
        var factor = Math.Min(width / _width, height / _height);
        return _places.Select(p => new ScatteredCoaster(p.X * factor, p.Y * factor, p.Diameter * factor)).ToList();
    }

    private readonly record struct PlanKey(int Count, int Columns, int Rows, int Seed);
}
