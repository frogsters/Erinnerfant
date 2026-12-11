using System.Text;

namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Validates and normalizes the phone number of the first emergency contact.
/// </summary>
public static class EmergencyPhoneNumber
{
    /// <summary>Minimum number of digits; short numbers such as 112 or 144 are valid emergency numbers.</summary>
    public const int MinimumDigits = 3;

    /// <summary>Maximum number of digits of an international number (E.164).</summary>
    public const int MaximumDigits = 15;

    /// <summary>
    /// Normalizes an entered number to an optional leading <c>+</c> followed by digits only, e.g.
    /// "+43 664 / 123-45 67" becomes "+436641234567". Spaces, slashes, dashes, dots and parentheses are ignored.
    /// </summary>
    /// <param name="input">The entered number.</param>
    /// <param name="normalized">The normalized number when valid.</param>
    /// <returns><c>false</c> if the number contains other characters or has too few or too many digits.</returns>
    public static bool TryNormalize(string? input, out string normalized)
    {
        normalized = string.Empty;
        if (string.IsNullOrWhiteSpace(input))
        {
            return false;
        }

        var trimmed = input.Trim();
        var builder = new StringBuilder(trimmed.Length);
        var digits = 0;
        for (var i = 0; i < trimmed.Length; i++)
        {
            var c = trimmed[i];
            if (char.IsAsciiDigit(c))
            {
                builder.Append(c);
                digits++;
            }
            else if (c == '+' && i == 0)
            {
                builder.Append(c);
            }
            else if (c is not (' ' or '/' or '-' or '.' or '(' or ')'))
            {
                return false;
            }
        }

        if (digits is < MinimumDigits or > MaximumDigits)
        {
            return false;
        }

        normalized = builder.ToString();
        return true;
    }
}
