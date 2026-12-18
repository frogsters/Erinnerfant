using Erinnerfant.Models;

namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Which contacts the start page shows (issues #119, #96): only the favorites, ordered either automatically
/// (hearts, stars, latest call, name) or in the caregiver's manual order from the Favorites widget configuration.
/// </summary>
public static class StartPageContacts
{
    /// <summary>Most contacts the former automatic choice showed; only the one-time favorites migration still uses it.</summary>
    public const int LegacyAutomaticCount = 6;

    /// <summary>Gets the active favorites in the automatic order of the start page.</summary>
    /// <param name="contacts">The stored contacts.</param>
    /// <param name="favoriteIds">The ids of the favorites; an empty set shows nobody.</param>
    public static IEnumerable<SocialContact> SelectFavorites(IEnumerable<SocialContact> contacts, IReadOnlySet<Guid> favoriteIds) =>
        SelectFavorites(contacts, favoriteIds, manualOrder: null);

    /// <summary>
    /// Gets the active favorites in <paramref name="manualOrder"/> when provided, with any remaining favorites
    /// appended in automatic order. Passing <c>null</c> or an empty list uses the automatic order (issue #96).
    /// </summary>
    public static IEnumerable<SocialContact> SelectFavorites(
        IEnumerable<SocialContact> contacts,
        IReadOnlySet<Guid> favoriteIds,
        IReadOnlyList<Guid>? manualOrder)
    {
        ArgumentNullException.ThrowIfNull(contacts);
        ArgumentNullException.ThrowIfNull(favoriteIds);

        var activeFavorites = contacts.Where(c => c.IsActive && favoriteIds.Contains(c.Id)).ToList();
        if (manualOrder is null || manualOrder.Count == 0)
        {
            return Order(activeFavorites);
        }

        var byId = activeFavorites.ToDictionary(c => c.Id);
        var ordered = new List<SocialContact>(activeFavorites.Count);
        var placed = new HashSet<Guid>();
        foreach (var id in manualOrder)
        {
            if (byId.TryGetValue(id, out var contact) && placed.Add(id))
            {
                ordered.Add(contact);
            }
        }

        if (ordered.Count < activeFavorites.Count)
        {
            ordered.AddRange(Order(activeFavorites.Where(c => !placed.Contains(c.Id))));
        }

        return ordered;
    }

    /// <summary>
    /// Moves <paramref name="contactId"/> by <paramref name="offset"/> positions (-1 up, +1 down), clamping at ends (issue #96).
    /// </summary>
    public static IReadOnlyList<Guid> MoveInOrder(IReadOnlyList<Guid> currentOrder, Guid contactId, int offset)
    {
        ArgumentNullException.ThrowIfNull(currentOrder);
        var list = currentOrder.Distinct().ToList();
        var index = list.IndexOf(contactId);
        if (index < 0)
        {
            return list;
        }

        var target = Math.Clamp(index + offset, 0, list.Count - 1);
        if (target == index)
        {
            return list;
        }

        list.RemoveAt(index);
        list.Insert(target, contactId);
        return list;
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
