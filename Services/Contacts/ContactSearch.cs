using System.Globalization;
using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Finds contacts by part of their name, limited to a short list so even a large address book stays
/// easy to scan.
/// </summary>
public static class ContactSearch
{
    /// <summary>Default maximum number of contacts shown at once.</summary>
    public const int DefaultMaxResults = 30;

    /// <summary>Gets the contacts whose name contains <paramref name="query"/>, ignoring case; all for an empty query.</summary>
    /// <param name="contacts">The contacts in display order.</param>
    /// <param name="query">Part of the name, or <c>null</c>.</param>
    /// <param name="maxResults">Maximum number of contacts returned.</param>
    public static ContactSearchResult Find(IEnumerable<SocialContact> contacts, string? query, int maxResults = DefaultMaxResults)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxResults);

        var term = query?.Trim();
        var compare = CultureInfo.CurrentCulture.CompareInfo;
        var matches = string.IsNullOrEmpty(term)
            ? contacts
            : contacts.Where(c => compare.IndexOf(c.DisplayName, term, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0);

        var found = matches.Take(maxResults + 1).ToList();
        return found.Count > maxResults
            ? new ContactSearchResult(found.Take(maxResults).ToList(), HasMore: true)
            : new ContactSearchResult(found, HasMore: false);
    }
}

/// <summary>Result of <see cref="ContactSearch.Find"/>.</summary>
/// <param name="Contacts">The contacts found, at most the requested number.</param>
/// <param name="HasMore">Whether further contacts match.</param>
public sealed record ContactSearchResult(IReadOnlyList<SocialContact> Contacts, bool HasMore);
