using System.Globalization;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Converts settings values to and from the strings kept in the platform preferences.
/// Names are stored instead of numbers, so reordering or adding enum members never changes stored settings.
/// </summary>
public static class SettingsValueParser
{
    private const string TrueValue = "true";
    private const string FalseValue = "false";

    /// <summary>Gets the value stored for <paramref name="value"/>.</summary>
    public static string ToStoredValue<T>(T value)
        where T : struct, Enum => value.ToString();

    /// <summary>Parses a stored value; unknown names and undefined numbers are rejected.</summary>
    /// <param name="stored">The stored string, or <c>null</c> if nothing is stored.</param>
    /// <param name="value">The parsed value when successful.</param>
    /// <returns><c>true</c> if <paramref name="stored"/> denotes a defined member.</returns>
    public static bool TryParse<T>(string? stored, out T value)
        where T : struct, Enum
    {
        value = default;
        return !string.IsNullOrWhiteSpace(stored)
            && Enum.TryParse(stored.Trim(), ignoreCase: false, out value)
            && Enum.IsDefined(value);
    }

    /// <summary>Gets the value stored for a switch.</summary>
    public static string ToStoredValue(bool value) => value ? TrueValue : FalseValue;

    /// <summary>Parses a stored switch; only the values written by <see cref="ToStoredValue(bool)"/> are accepted.</summary>
    public static bool TryParseFlag(string? stored, out bool value)
    {
        value = stored == TrueValue;
        return stored is TrueValue or FalseValue;
    }

    /// <summary>Converts a whole number to its stored, culture-invariant form.</summary>
    public static string ToStoredValue(int value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Parses a stored whole number; only plain culture-invariant digits with an optional sign are accepted.</summary>
    public static bool TryParseNumber(string? stored, out int value) =>
        int.TryParse(stored, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}
