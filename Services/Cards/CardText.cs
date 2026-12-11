using System.Text;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Pure text rules of the proactive cards (issue #24): producers such as the periodic worker (#22) shorten the short
/// description to about <see cref="DefaultMaxLength"/> characters before publishing, at a word boundary, so the
/// two-line text of a card never ends in the middle of a word.
/// </summary>
public static class CardText
{
    /// <summary>Default maximum length of a card's short description, including the ellipsis.</summary>
    public const int DefaultMaxLength = 80;

    /// <summary>Character appended to a shortened text.</summary>
    public const string Ellipsis = "…";

    /// <summary>
    /// A word boundary is only used if it keeps at least this share of the allowed length; a single very long word is
    /// cut hard instead of leaving an almost empty line.
    /// </summary>
    private const double MinimumKeptShare = 0.5;

    /// <summary>
    /// Collapses all whitespace, including line breaks, to single spaces and shortens the text to at most
    /// <paramref name="maxLength"/> characters at the last word boundary, followed by <see cref="Ellipsis"/>.
    /// </summary>
    /// <param name="text">The text to shorten; <c>null</c> yields an empty string.</param>
    /// <param name="maxLength">Maximum length of the result including the ellipsis; at least 2.</param>
    /// <returns>The normalized text, unchanged if it fits.</returns>
    public static string PreTruncate(string? text, int maxLength = DefaultMaxLength)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxLength, 2);

        var normalized = Normalize(text);
        if (normalized.Length <= maxLength)
        {
            return normalized;
        }

        // Room for the ellipsis; a space right after the limit means the limit itself is a word boundary.
        var limit = maxLength - Ellipsis.Length;
        var cut = normalized[limit] == ' ' ? limit : normalized.LastIndexOf(' ', limit - 1);
        if (cut < limit * MinimumKeptShare)
        {
            cut = limit;
        }

        return normalized[..cut].TrimEnd(' ', ',', ';', ':', '-', '–', '.') + Ellipsis;
    }

    private static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        var pendingSpace = false;
        foreach (var c in text.Trim())
        {
            if (char.IsWhiteSpace(c))
            {
                pendingSpace = true;
                continue;
            }

            if (pendingSpace)
            {
                builder.Append(' ');
                pendingSpace = false;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }
}
