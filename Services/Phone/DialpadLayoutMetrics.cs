namespace Erinnerfant.Services.Phone;

/// <summary>Heights of the dialpad of the phone page for one available height (issue #144).</summary>
/// <param name="KeyHeight">Height of every key of the keypad.</param>
/// <param name="TopMinimumHeight">Smallest height of the area above the keypad with the number and the suggestions.</param>
public readonly record struct DialpadLayout(double KeyHeight, double TopMinimumHeight);

/// <summary>
/// Sizes the keys of the phone page dialpad to the available height (issue #144). The keypad has five rows of keys with
/// a fixed minimum height of 80 dp, which left almost no room for the dialled number and the contact suggestions on
/// tall keys or large text. The area above the keypad keeps a minimum height first; the keys share what remains and
/// shrink from 80 dp down to the minimum touch target of 48 dp.
/// </summary>
public static class DialpadLayoutMetrics
{
    /// <summary>Number of key rows of the dialpad.</summary>
    public const int KeyRows = 5;

    /// <summary>Height of a key when there is enough room, as for the PIN keys.</summary>
    public const double PreferredKeyHeight = 80;

    /// <summary>Smallest key height; the minimum touch target.</summary>
    public const double MinimumKeyHeight = 48;

    /// <summary>
    /// Room kept above the keypad at normal text size: the dialled number and one contact suggestion.
    /// It grows with the text size, because both grow with it.
    /// </summary>
    public const double PreferredTopHeight = 136;

    /// <summary>
    /// Calculates the key height and the minimum height of the area above the keypad.
    /// </summary>
    /// <param name="availableHeight">Height of the dialpad, the area above the keypad plus the keypad.</param>
    /// <param name="rowSpacing">Gap between the area above the keypad and the keypad, and between the key rows.</param>
    /// <param name="textScale">Factor of the chosen text size tier.</param>
    public static DialpadLayout Calculate(double availableHeight, double rowSpacing, double textScale)
    {
        var spacing = double.IsFinite(rowSpacing) && rowSpacing > 0 ? rowSpacing : 0;
        var scale = double.IsFinite(textScale) && textScale > 0 ? textScale : 1;
        var preferredTop = Math.Round(PreferredTopHeight * scale);
        var gaps = (KeyRows - 1) * spacing;

        if (!double.IsFinite(availableHeight) || availableHeight <= 0)
        {
            return new DialpadLayout(PreferredKeyHeight, preferredTop);
        }

        var forKeys = availableHeight - preferredTop - spacing;
        var fittingKey = (forKeys - gaps) / KeyRows;
        if (fittingKey >= PreferredKeyHeight)
        {
            return new DialpadLayout(PreferredKeyHeight, preferredTop);
        }

        if (fittingKey >= MinimumKeyHeight)
        {
            return new DialpadLayout(Math.Floor(fittingKey), preferredTop);
        }

        // Even the smallest keys leave less than the preferred room above: keep the keys usable and give the rest to the top.
        var minimumKeypad = KeyRows * MinimumKeyHeight + gaps;
        var top = Math.Max(0, availableHeight - spacing - minimumKeypad);
        return new DialpadLayout(MinimumKeyHeight, Math.Floor(top));
    }

    /// <summary>Gets the height of the keypad with keys of <paramref name="keyHeight"/>.</summary>
    public static double GetKeypadHeight(double keyHeight, double rowSpacing) =>
        KeyRows * keyHeight + (KeyRows - 1) * Math.Max(0, rowSpacing);
}
