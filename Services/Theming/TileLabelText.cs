using System.Globalization;
using System.Text;

namespace Erinnerfant.Services.Theming;

/// <summary>
/// Keeps the words of a tile label together when it wraps (issue #62). Android breaks a word that is wider than the
/// column in the middle (<c>WhatsAp / p</c>) as soon as a second line is allowed. Gluing the characters of every word
/// with the invisible word joiner U+2060 removes these break opportunities, so a word either fits on its line or is cut
/// with an ellipsis, while names of several words still wrap at the spaces.
/// </summary>
public static class TileLabelText
{
    /// <summary>The invisible word joiner (U+2060) that prevents a line break between two characters.</summary>
    public const char WordJoiner = '\u2060';

    /// <summary>
    /// Returns <paramref name="text"/> with a word joiner between neighbouring letters, digits and combining marks of
    /// the same word. Spaces, hyphens and other punctuation stay break opportunities.
    /// </summary>
    /// <param name="text">The label text, or <see langword="null"/>.</param>
    /// <returns>The glued text, or the input unchanged when it is <see langword="null"/> or shorter than two characters.</returns>
    public static string? KeepWordsTogether(string? text)
    {
        if (string.IsNullOrEmpty(text) || text.Length < 2 || text.Contains(WordJoiner))
        {
            return text;
        }

        var builder = new StringBuilder(text.Length * 2);
        var previousJoins = false;
        var enumerator = StringInfo.GetTextElementEnumerator(text);
        while (enumerator.MoveNext())
        {
            var element = enumerator.GetTextElement();
            var joins = IsWordElement(element);
            if (previousJoins && joins)
            {
                builder.Append(WordJoiner);
            }

            builder.Append(element);
            previousJoins = joins;
        }

        return builder.ToString();
    }

    private static bool IsWordElement(string element)
    {
        var category = CharUnicodeInfo.GetUnicodeCategory(element, 0);
        return char.IsLetterOrDigit(element, 0)
            || category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;
    }
}
