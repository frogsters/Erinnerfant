using System.Text;

namespace Erinnerfant.Services.Phone;

/// <summary>What is wrong with a contact entered in the phonebook.</summary>
public enum PhonebookDraftError
{
    /// <summary>The contact can be saved.</summary>
    None,

    /// <summary>The name is empty.</summary>
    NameMissing,

    /// <summary>No phone number was entered.</summary>
    NumberMissing,

    /// <summary>A phone number contains other characters than digits and the usual separators, or too few digits.</summary>
    NumberInvalid
}

/// <summary>Cleans up and checks names and numbers entered in the phonebook (issue #97).</summary>
public static class PhonebookValidation
{
    /// <summary>Longest name that is saved.</summary>
    public const int MaxNameLength = 100;

    /// <summary>Longest phone number that is saved, separators included.</summary>
    public const int MaxNumberLength = 40;

    /// <summary>Fewest digits of a phone number, so that short codes such as "112" still fit.</summary>
    public const int MinNumberDigits = 3;

    private const string Separators = " /-().";

    /// <summary>Trims a name and collapses runs of white space.</summary>
    public static string NormalizeName(string? name) => CollapseWhiteSpace(name);

    /// <summary>Trims a number and collapses runs of white space; the formatting is otherwise kept as entered.</summary>
    public static string NormalizeNumber(string? number) => CollapseWhiteSpace(number);

    /// <summary>
    /// Gets a value indicating whether <paramref name="number"/> can be dialed: digits, "*" and "#", a leading "+" and the
    /// usual separators, with at least <see cref="MinNumberDigits"/> digits.
    /// </summary>
    public static bool IsValidNumber(string? number)
    {
        var text = NormalizeNumber(number);
        if (text.Length == 0 || text.Length > MaxNumberLength)
        {
            return false;
        }

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            var allowed = char.IsAsciiDigit(c) || c is '*' or '#' || Separators.Contains(c) || (c == '+' && i == 0);
            if (!allowed)
            {
                return false;
            }
        }

        return text.Count(char.IsAsciiDigit) >= MinNumberDigits;
    }

    /// <summary>Checks a contact before it is saved.</summary>
    public static PhonebookDraftError Validate(PhonebookContactDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);
        if (NormalizeName(draft.DisplayName).Length == 0)
        {
            return PhonebookDraftError.NameMissing;
        }

        var numbers = draft.Numbers.Select(n => NormalizeNumber(n.Number)).Where(n => n.Length > 0).ToList();
        if (numbers.Count == 0)
        {
            return PhonebookDraftError.NumberMissing;
        }

        return numbers.All(IsValidNumber) ? PhonebookDraftError.None : PhonebookDraftError.NumberInvalid;
    }

    private static string CollapseWhiteSpace(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(text.Length);
        foreach (var part in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (builder.Length > 0)
            {
                builder.Append(' ');
            }

            builder.Append(part);
        }

        return builder.ToString();
    }
}
