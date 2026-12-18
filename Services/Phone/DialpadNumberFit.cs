namespace Erinnerfant.Services.Phone;

/// <summary>Font size of the dialled number and whether its start is cut off (issue #144).</summary>
/// <param name="FontSize">Font size that keeps the number on one line, if possible.</param>
/// <param name="TruncateStart">Whether even the smallest font does not fit, so the start of the number is cut off.</param>
public readonly record struct DialpadNumberAppearance(double FontSize, bool TruncateStart);

/// <summary>
/// Keeps a long dialled number on one line (issue #144): it shrinks from the size of the current text tier down to a
/// legible minimum, and only then cuts off the start, so the last digits stay visible.
/// </summary>
public static class DialpadNumberFit
{
    /// <summary>Smallest font size of the dialled number.</summary>
    public const double MinimumFontSize = 16;

    /// <summary>Estimated width of a digit or sign relative to the font size, slightly generous for bold text.</summary>
    private const double CharacterWidthFactor = 0.6;

    /// <summary>Space kept free on both sides of the number.</summary>
    private const double HorizontalInset = 8;

    /// <summary>Chooses the font size for <paramref name="text"/> in <paramref name="availableWidth"/>.</summary>
    public static DialpadNumberAppearance Fit(string? text, double availableWidth, double preferredFontSize)
    {
        var preferred = double.IsFinite(preferredFontSize) && preferredFontSize > 0 ? preferredFontSize : 30;
        var minimum = Math.Min(MinimumFontSize, preferred);
        if (string.IsNullOrEmpty(text) || !double.IsFinite(availableWidth) || availableWidth <= 0)
        {
            return new DialpadNumberAppearance(preferred, false);
        }

        var width = Math.Max(0, availableWidth - 2 * HorizontalInset);
        var needed = text.Length * CharacterWidthFactor;
        if (needed * preferred <= width)
        {
            return new DialpadNumberAppearance(preferred, false);
        }

        var fitted = Math.Floor(width / needed);
        return fitted >= minimum
            ? new DialpadNumberAppearance(fitted, false)
            : new DialpadNumberAppearance(minimum, true);
    }
}
