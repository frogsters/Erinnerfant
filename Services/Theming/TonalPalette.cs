namespace Erinnerfant.Services.Theming;

/// <summary>
/// One Material You tonal palette: the 13 shades Android 12+ exposes per color family
/// (for example <c>system_accent1_0</c> … <c>system_accent1_1000</c>; 0 is white, 1000 is black).
/// </summary>
public sealed class TonalPalette : IEquatable<TonalPalette>
{
    private static readonly int[] ShadeValues = { 0, 10, 50, 100, 200, 300, 400, 500, 600, 700, 800, 900, 1000 };

    private readonly RgbColor[] _colors;

    /// <summary>
    /// Initializes a new instance of the <see cref="TonalPalette"/> class.
    /// </summary>
    /// <param name="shades">A color for every shade in <see cref="Shades"/>.</param>
    /// <exception cref="ArgumentException">A shade is missing.</exception>
    public TonalPalette(IReadOnlyDictionary<int, RgbColor> shades)
    {
        ArgumentNullException.ThrowIfNull(shades);
        _colors = Shades
            .Select(shade => shades.TryGetValue(shade, out var color)
                ? color
                : throw new ArgumentException($"Shade {shade} is missing.", nameof(shades)))
            .ToArray();
    }

    /// <summary>Gets the shades of a tonal palette from lightest to darkest.</summary>
    public static IReadOnlyList<int> Shades => ShadeValues;

    /// <summary>Gets the color of <paramref name="shade"/>.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="shade"/> is not in <see cref="Shades"/>.</exception>
    public RgbColor this[int shade]
    {
        get
        {
            var index = Array.IndexOf(ShadeValues, shade);
            return index >= 0 ? _colors[index] : throw new ArgumentOutOfRangeException(nameof(shade), shade, "Unknown shade.");
        }
    }

    /// <inheritdoc />
    public bool Equals(TonalPalette? other) => other is not null && _colors.SequenceEqual(other._colors);

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as TonalPalette);

    /// <inheritdoc />
    public override int GetHashCode()
    {
        var hash = default(HashCode);
        foreach (var color in _colors)
        {
            hash.Add(color);
        }

        return hash.ToHashCode();
    }
}

/// <summary>
/// The Material You color families Erinnerfant derives its dynamic palettes from.
/// </summary>
/// <param name="Accent1">Main accent (<c>system_accent1_*</c>).</param>
/// <param name="Accent2">Muted secondary accent (<c>system_accent2_*</c>).</param>
/// <param name="Neutral1">Neutral surfaces and text (<c>system_neutral1_*</c>).</param>
/// <param name="Neutral2">Tinted neutrals for outlines and secondary text (<c>system_neutral2_*</c>).</param>
public sealed record DynamicColorSeed(TonalPalette Accent1, TonalPalette Accent2, TonalPalette Neutral1, TonalPalette Neutral2);
