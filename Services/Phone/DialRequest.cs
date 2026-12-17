namespace Erinnerfant.Services.Phone;

/// <summary>
/// Reads the number of a dialing request another app or a <c>tel:</c> link sends to the default phone app (issue #97).
/// </summary>
public static class DialRequest
{
    /// <summary>Android action that opens the dialpad, optionally with a number.</summary>
    public const string ActionDial = "android.intent.action.DIAL";

    /// <summary>Android action that shows a <c>tel:</c> URI.</summary>
    public const string ActionView = "android.intent.action.VIEW";

    /// <summary>URI scheme of phone numbers.</summary>
    public const string TelScheme = "tel";

    /// <summary>
    /// Reads a dialing request: <see cref="ActionDial"/> with or without a <c>tel:</c> number, or <see cref="ActionView"/> with one.
    /// </summary>
    /// <param name="action">The intent action.</param>
    /// <param name="scheme">The scheme of the intent data, or <c>null</c>.</param>
    /// <param name="schemeSpecificPart">The decoded part after the scheme, e.g. the number of a <c>tel:</c> URI.</param>
    /// <param name="number">The number to put on the dialpad; empty if the request has none.</param>
    /// <returns><c>true</c> if the intent is a dialing request.</returns>
    public static bool TryParse(string? action, string? scheme, string? schemeSpecificPart, out string number)
    {
        number = string.Empty;
        var isTel = string.Equals(scheme, TelScheme, StringComparison.OrdinalIgnoreCase);
        var isDialRequest = action switch
        {
            ActionDial => scheme is null || isTel,
            ActionView => isTel,
            _ => false
        };
        if (!isDialRequest)
        {
            return false;
        }

        number = isTel ? ToDialpadText(schemeSpecificPart) : string.Empty;
        return true;
    }

    /// <summary>
    /// Keeps the characters the dialpad can show: digits, <c>*</c>, <c>#</c> and a leading <c>+</c>; the rest, such as spaces or
    /// a <c>;phone-context</c> suffix, is dropped. The result has at most <see cref="PhonebookValidation.MaxNumberLength"/> characters.
    /// </summary>
    public static string ToDialpadText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return string.Empty;
        }

        var end = text.IndexOfAny([';', ',', '?']);
        var relevant = end >= 0 ? text[..end] : text;
        var result = new System.Text.StringBuilder(relevant.Length);
        foreach (var c in relevant)
        {
            if (char.IsAsciiDigit(c) || c is '*' or '#' || (c == '+' && result.Length == 0))
            {
                result.Append(c);
            }
        }

        return result.Length > PhonebookValidation.MaxNumberLength
            ? result.ToString(0, PhonebookValidation.MaxNumberLength)
            : result.ToString();
    }
}
