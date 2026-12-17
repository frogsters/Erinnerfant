using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Which contacts the start page shows (issue #119): only the favorites, ordered by importance, the latest call and name.
/// </summary>
public static class StartPageContacts
{
    /// <summary>Most contacts the former automatic choice showed; only the one-time favorites migration still uses it.</summary>
    public const int LegacyAutomaticCount = 6;

    /// <summary>Gets the active favorites in the order of the start page.</summary>
    /// <param name="contacts">The stored contacts.</param>
    /// <param name="favoriteIds">The ids of the favorites; an empty set shows nobody.</param>
    public static IEnumerable<SocialContact> SelectFavorites(IEnumerable<SocialContact> contacts, IReadOnlySet<Guid> favoriteIds)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(favoriteIds);
        return Order(contacts.Where(c => c.IsActive && favoriteIds.Contains(c.Id)));
    }

    /// <summary>
    /// Gets the contacts the start page showed automatically before issue #119 while nobody was chosen: hearts, then stars,
    /// then the most recently called, then by name, at most <see cref="LegacyAutomaticCount"/>.
    /// </summary>
    public static IEnumerable<SocialContact> SelectLegacyAutomatic(IEnumerable<SocialContact> contacts)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        return Order(contacts.Where(c => c.IsActive)).Take(LegacyAutomaticCount);
    }

    private static IEnumerable<SocialContact> Order(IEnumerable<SocialContact> contacts) =>
        contacts
            .OrderByDescending(c => c.Importance == ContactImportance.Heart)
            .ThenByDescending(c => c.Importance == ContactImportance.Star)
            .ThenByDescending(c => c.LastCalledAtUtc ?? DateTime.MinValue)
            .ThenBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase);
}
