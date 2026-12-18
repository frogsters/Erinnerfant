namespace Erinnerfant.Services.Phone;

/// <summary>Heights of the dialpad of the phone page for one available height (issue #144).</summary>
/// <param name="NumberRowHeight">Guaranteed height of the row with the dialled number; it is never squeezed.</param>
/// <param name="KeyHeight">Height of every key of the keypad.</param>
/// <param name="KeySpacing">Gap between the key rows and columns.</param>
/// <param name="ExtrasHeight">Height left for the suggestions and "Alle Kontakte"; may be zero.</param>
/// <param name="ShowAllContacts">Whether "Alle Kontakte" is shown as a full button with its label.</param>
/// <param name="ShowAllContactsIcon">Whether "Alle Kontakte" is shown as a compact icon button instead.</param>
/// <param name="ShowSuggestions">Whether the suggestions get enough room to be usable.</param>
public readonly record struct DialpadLayout(
    double NumberRowHeight,
    double KeyHeight,
    double KeySpacing,
    double ExtrasHeight,
    bool ShowAllContacts,
    bool ShowAllContactsIcon,
    bool ShowSuggestions);

/// <summary>
/// Shares the height of the phone page dialpad by priority (issue #144): first the dialled number, which always gets
/// a full line at the current text size, then the keys, which shrink from 80 dp to the minimum touch target of 48 dp
/// and close their gaps before they shrink further. The suggestions and "Alle Kontakte" get only what remains and may
/// shrink to nothing; "Alle Kontakte" then becomes a compact icon button or hides.
/// </summary>
public static class DialpadLayoutMetrics
{
    /// <summary>Number of key rows of the dialpad.</summary>
    public const int KeyRows = 5;

    /// <summary>Height of a key when there is enough room, as for the PIN keys.</summary>
    public const double PreferredKeyHeight = 80;

    /// <summary>Smallest key height; the minimum touch target.</summary>
    public const double MinimumKeyHeight = 48;

    /// <summary>Smallest gap between key rows when the page is short.</summary>
    public const double MinimumKeySpacing = 2;

    /// <summary>Height of the "Alle Kontakte" button with its label.</summary>
    public const double AllContactsButtonHeight = 56;

    /// <summary>Smallest height in which a contact suggestion is still usable.</summary>
    public const double MinimumSuggestionHeight = 32;

    /// <summary>Line height factor of the bold dialled number, with a little room for the font's descent.</summary>
    private const double NumberLineFactor = 1.4;

    /// <summary>Gets the height of one line of the dialled number at <paramref name="numberFontSize"/>, at least 48 dp.</summary>
    public static double GetNumberRowHeight(double numberFontSize)
    {
        var size = double.IsFinite(numberFontSize) && numberFontSize > 0 ? numberFontSize : 30;
        return Math.Max(MinimumKeyHeight, Math.Ceiling(size * NumberLineFactor) + 4);
    }

    /// <summary>
    /// Calculates the layout for the area that holds the number, "Alle Kontakte", the suggestions and the keypad.
    /// </summary>
    /// <param name="availableHeight">Height of that area.</param>
    /// <param name="rowSpacing">Gap between the number, the extras and the keypad, and between the key rows.</param>
    /// <param name="numberFontSize">Current size of the dialled number (<c>FontSizeHeadline</c>).</param>
    public static DialpadLayout Calculate(double availableHeight, double rowSpacing, double numberFontSize)
    {
        var spacing = double.IsFinite(rowSpacing) && rowSpacing > 0 ? rowSpacing : 0;
        var numberRow = GetNumberRowHeight(numberFontSize);
        if (!double.IsFinite(availableHeight) || availableHeight <= 0)
        {
            return Build(numberRow, PreferredKeyHeight, spacing, double.PositiveInfinity);
        }

        // Two gaps: number to extras, extras to keypad. Reserving both keeps the number safe even when the extras collapse.
        var forKeys = availableHeight - numberRow - 2 * spacing;
        var (keyHeight, keySpacing) = FitKeys(forKeys, spacing);
        var extras = Math.Max(0, forKeys - GetKeypadHeight(keyHeight, keySpacing));
        return Build(numberRow, keyHeight, keySpacing, extras);
    }

    /// <summary>Fits five key rows into <paramref name="forKeys"/>: full keys, then tighter gaps, then smaller keys.</summary>
    private static (double KeyHeight, double KeySpacing) FitKeys(double forKeys, double spacing)
    {
        if (forKeys >= GetKeypadHeight(PreferredKeyHeight, spacing))
        {
            return (PreferredKeyHeight, spacing);
        }

        var tightSpacing = Math.Min(spacing, MinimumKeySpacing);
        var spacingForFullKeys = (forKeys - KeyRows * PreferredKeyHeight) / (KeyRows - 1);
        if (spacingForFullKeys >= tightSpacing)
        {
            return (PreferredKeyHeight, Math.Floor(spacingForFullKeys));
        }

        var fitted = Math.Floor((forKeys - (KeyRows - 1) * tightSpacing) / KeyRows);
        if (fitted >= MinimumKeyHeight)
        {
            return (fitted, tightSpacing);
        }

        // Only below the touch target when the number line and the smallest keys together do not fit otherwise;
        // the number has priority.
        return (Math.Max(0, fitted), tightSpacing);
    }

    private static DialpadLayout Build(double numberRow, double keyHeight, double keySpacing, double extras)
    {
        var full = extras >= AllContactsButtonHeight;
        var icon = !full && extras >= MinimumKeyHeight;
        var contactsHeight = full ? AllContactsButtonHeight : icon ? MinimumKeyHeight : 0;
        var suggestions = extras - contactsHeight >= MinimumSuggestionHeight;
        return new DialpadLayout(numberRow, keyHeight, keySpacing, extras, full, icon, suggestions);
    }

    /// <summary>Gets the height of the keypad with keys of <paramref name="keyHeight"/>.</summary>
    public static double GetKeypadHeight(double keyHeight, double keySpacing) =>
        KeyRows * keyHeight + (KeyRows - 1) * Math.Max(0, keySpacing);
}
