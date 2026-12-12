using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Erinnerfant.Services.Matching;

/// <summary>
/// Normalizes German answers (issue #35): lower case, common abbreviations expanded, punctuation removed. The match key
/// additionally folds umlauts and ß and drops other diacritics, so "München", "Muenchen" and "MÜNCHEN" are equal.
/// </summary>
public static partial class TextNormalizer
{
    private static readonly (Regex Pattern, string Replacement)[] Abbreviations =
    [
        Abbreviation("z.b.", "zum beispiel"),
        Abbreviation("u.a.", "unter anderem"),
        Abbreviation("bzw.", "beziehungsweise"),
        Abbreviation("ca.", "circa"),
        Abbreviation("nr.", "nummer"),
        Abbreviation("str.", "strasse"),
        Abbreviation("evtl.", "eventuell"),
        Abbreviation("vllt.", "vielleicht"),
        Abbreviation("min.", "minuten"),
        Abbreviation("std.", "stunden"),
        Abbreviation("usw.", "und so weiter"),
        Abbreviation("dr.", "doktor"),
        Abbreviation("hr.", "herr"),
        Abbreviation("fr.", "frau")
    ];

    /// <summary>Normalizes <paramref name="input"/>; umlauts are kept.</summary>
    public static string Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var text = input.Normalize(NormalizationForm.FormC).ToLower(CultureInfo.InvariantCulture);
        text = StreetSuffix().Replace(text, "$1strasse ");
        foreach (var (pattern, replacement) in Abbreviations)
        {
            text = pattern.Replace(text, replacement + " ");
        }

        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
            }
            else if (c is not ('\'' or '’' or '´' or '`'))
            {
                builder.Append(' ');
            }
        }

        return Whitespace().Replace(builder.ToString(), " ").Trim();
    }

    /// <summary>Gets the comparison key: the normalized text with umlauts and ß folded and other diacritics removed.</summary>
    public static string ToMatchKey(string? input)
    {
        var text = Normalize(input)
            .Replace("ä", "ae", StringComparison.Ordinal)
            .Replace("ö", "oe", StringComparison.Ordinal)
            .Replace("ü", "ue", StringComparison.Ordinal)
            .Replace("ß", "ss", StringComparison.Ordinal);
        var builder = new StringBuilder(text.Length);
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>Gets the words of the match key.</summary>
    public static string[] Tokenize(string? input) =>
        ToMatchKey(input).Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static (Regex, string) Abbreviation(string abbreviation, string replacement)
    {
        var pattern = string.Join(@"\.\s*", abbreviation.TrimEnd('.').Split('.').Select(Regex.Escape)) + @"\.";
        return (new Regex(@"(?<![\p{L}\p{N}])" + pattern, RegexOptions.CultureInvariant), replacement);
    }

    [GeneratedRegex(@"(\p{L})str\.")]
    private static partial Regex StreetSuffix();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
