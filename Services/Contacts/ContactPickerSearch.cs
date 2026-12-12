using System.Globalization;

namespace Erinnerfant.Services.Contacts;

/// <summary>A contact that <see cref="ContactPickerSearch"/> can find by name, group or phone number.</summary>
public interface IContactSearchable
{
    /// <summary>Gets the text searched by name: the name, the group and the numbers as stored.</summary>
    string SearchText { get; }

    /// <summary>Gets the digits of the phone numbers without formatting and leading zeros, separated by spaces.</summary>
    string PhoneDigits { get; }
}

/// <summary>
/// Searches a large address book (hundreds of contacts) for the contact picker of the start page settings:
/// by name, by social group or by part of a phone number, ignoring case, accents and number formatting.
/// </summary>
public static class ContactPickerSearch
{
    /// <summary>Maximum number of contacts listed at once; further matches ask for a narrower search.</summary>
    public const int MaxResults = 100;

    /// <summary>Number of digits from which a query is also searched in the phone numbers.</summary>
    public const int MinPhoneDigits = 3;

    private const CompareOptions Loose = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

    /// <summary>Builds <see cref="IContactSearchable.SearchText"/> from its parts.</summary>
    public static string BuildSearchText(string name, string groupTitle, IEnumerable<string> numbers) =>
        string.Join(' ', new[] { name, groupTitle }.Concat(numbers).Where(part => part.Length > 0));

    /// <summary>Builds <see cref="IContactSearchable.PhoneDigits"/> from the numbers as stored.</summary>
    public static string BuildPhoneDigits(IEnumerable<string> numbers) =>
        string.Join(' ', numbers.Select(Digits).Where(digits => digits.Length > 0));

    /// <summary>Gets the contacts that match <paramref name="query"/>; the first ones in order for an empty query.</summary>
    /// <param name="contacts">The contacts in display order.</param>
    /// <param name="query">Words of the name or group, or digits of a phone number; <c>null</c> for all.</param>
    /// <param name="maxResults">Maximum number of contacts returned.</param>
    public static ContactPickerResult<T> Find<T>(IReadOnlyList<T> contacts, string? query, int maxResults = MaxResults)
        where T : IContactSearchable
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxResults);

        var words = (query ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var digits = Digits(query ?? string.Empty);
        var matches = words.Length == 0
            ? contacts
            : contacts.Where(c => Matches(c, words, digits));

        var found = matches.Take(maxResults + 1).ToList();
        return found.Count > maxResults
            ? new ContactPickerResult<T>(found.Take(maxResults).ToList(), HasMore: true)
            : new ContactPickerResult<T>(found, HasMore: false);
    }

    private static bool Matches(IContactSearchable contact, string[] words, string digits)
    {
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        if (words.All(word => compare.IndexOf(contact.SearchText, word, Loose) >= 0))
        {
            return true;
        }

        return digits.Length >= MinPhoneDigits && contact.PhoneDigits.Contains(digits, StringComparison.Ordinal);
    }

    private static string Digits(string text) => new string(text.Where(char.IsAsciiDigit).ToArray()).TrimStart('0');
}

/// <summary>Result of <see cref="ContactPickerSearch.Find{T}"/>.</summary>
/// <typeparam name="T">The contact type.</typeparam>
/// <param name="Contacts">The contacts found, at most the requested number.</param>
/// <param name="HasMore">Whether further contacts match.</param>
public sealed record ContactPickerResult<T>(IReadOnlyList<T> Contacts, bool HasMore);
