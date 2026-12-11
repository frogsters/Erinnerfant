using System.Globalization;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Opaque sRGB color with 8 bits per channel, free of any UI framework so that palette logic stays testable.
/// </summary>
/// <param name="R">Red channel.</param>
/// <param name="G">Green channel.</param>
/// <param name="B">Blue channel.</param>
public readonly record struct RgbColor(byte R, byte G, byte B)
{
    /// <summary>Gets pure black.</summary>
    public static RgbColor Black { get; } = new(0, 0, 0);

    /// <summary>Gets pure white.</summary>
    public static RgbColor White { get; } = new(255, 255, 255);

    /// <summary>Creates a color from a packed ARGB value such as an Android color int; alpha is ignored.</summary>
    public static RgbColor FromArgb(int argb) => new((byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

    /// <summary>Creates a color from channel values between 0 and 1, as used by MAUI colors.</summary>
    public static RgbColor FromUnit(double red, double green, double blue) => new(ToByte(red), ToByte(green), ToByte(blue));

    /// <summary>Parses <c>#RRGGBB</c> or <c>#AARRGGBB</c>; alpha is ignored.</summary>
    /// <exception cref="FormatException"><paramref name="hex"/> is not a valid color.</exception>
    public static RgbColor Parse(string hex) =>
        TryParse(hex, out var color) ? color : throw new FormatException($"'{hex}' is not a #RRGGBB or #AARRGGBB color.");

    /// <summary>Tries to parse <c>#RRGGBB</c> or <c>#AARRGGBB</c>; alpha is ignored.</summary>
    public static bool TryParse(string? hex, out RgbColor color)
    {
        color = default;
        var value = hex?.Trim();
        if (value is null || value.Length is not (7 or 9) || value[0] != '#'
            || !uint.TryParse(value.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var packed))
        {
            return false;
        }

        color = FromArgb(unchecked((int)packed));
        return true;
    }

    /// <summary>Mixes this color with <paramref name="other"/>; 0 keeps this color, 1 yields <paramref name="other"/>.</summary>
    public RgbColor Blend(RgbColor other, double amount)
    {
        var t = Math.Clamp(amount, 0, 1);
        return new(Mix(R, other.R, t), Mix(G, other.G, t), Mix(B, other.B, t));
    }

    /// <summary>Gets the color as <c>#RRGGBB</c>.</summary>
    public string ToHex() => $"#{R:X2}{G:X2}{B:X2}";

    /// <inheritdoc />
    public override string ToString() => ToHex();

    private static byte ToByte(double unit) => (byte)Math.Round(Math.Clamp(unit, 0, 1) * 255);

    private static byte Mix(byte from, byte to, double t) => (byte)Math.Round(from + ((to - from) * t));
}
