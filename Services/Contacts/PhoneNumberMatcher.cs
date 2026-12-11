namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Compares phone numbers independent of formatting and of national or international notation, so
/// "+43 664 1234567", "0043664/1234567" and "0664 1234567" are the same number.
/// </summary>
/// <remarks>
/// Leading zeros (the trunk prefix "0" and the international prefix "00") are dropped; two numbers are
/// the same if the shorter one is a suffix of the longer one with at least <see cref="MatchKeyLength"/>
/// digits. The country code thus never has to be known.
/// </remarks>
public static class PhoneNumberMatcher
{
    /// <summary>Number of trailing digits forming the indexed match key; shorter numbers are never matched.</summary>
    public const int MatchKeyLength = 7;

    /// <summary>
    /// Gets the significant digits of a number without formatting and leading zeros, or <c>null</c> if it
    /// has fewer than <see cref="MatchKeyLength"/> of them (e.g. short codes or withheld numbers).
    /// </summary>
    public static string? GetSignificantDigits(string? number)
    {
        if (string.IsNullOrWhiteSpace(number))
        {
            return null;
        }

        var digits = new string(number.Where(char.IsAsciiDigit).ToArray()).TrimStart('0');
        return digits.Length >= MatchKeyLength ? digits : null;
    }

    /// <summary>Gets the indexed key of a number: its last <see cref="MatchKeyLength"/> significant digits, or <c>null</c>.</summary>
    public static string? GetMatchKey(string? number) =>
        GetSignificantDigits(number) is { } digits ? digits[^MatchKeyLength..] : null;

    /// <summary>Gets a value indicating whether two numbers denote the same phone line.</summary>
    public static bool AreSame(string? first, string? second)
    {
        var a = GetSignificantDigits(first);
        var b = GetSignificantDigits(second);
        if (a is null || b is null)
        {
            return false;
        }

        return a.Length >= b.Length
            ? a.EndsWith(b, StringComparison.Ordinal)
            : b.EndsWith(a, StringComparison.Ordinal);
    }
}
