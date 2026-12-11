namespace Erinnerfant.Services.Settings;

/// <summary>
/// Converts settings enums to and from the strings kept in the platform preferences.
/// Names are stored instead of numbers, so reordering or adding enum members never changes stored settings.
/// </summary>
public static class SettingsValueParser
{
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
}
