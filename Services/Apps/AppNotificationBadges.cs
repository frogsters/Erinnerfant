using System.Globalization;

namespace Erinnerfant.Services.Apps;

/// <summary>
/// Rules of the notification badges on the app tiles (issue #65): which notifications count and how the number is shown.
/// </summary>
public static class AppNotificationBadges
{
    /// <summary>Highest number shown; more appear as "9+", so a full mailbox causes no stress.</summary>
    public const int MaximumShownCount = 9;

    /// <summary>
    /// Counts the new items per app: ongoing notifications (music, downloads) and group summaries are left out, every other
    /// notification counts with its <see cref="ActiveNotification.Number"/>, at least 1.
    /// </summary>
    /// <param name="notifications">The notifications shown right now.</param>
    /// <returns>The count per package name; apps without news are missing.</returns>
    public static IReadOnlyDictionary<string, int> Count(IEnumerable<ActiveNotification> notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var notification in notifications.Where(n => n.IsNews))
        {
            counts[notification.PackageName] = counts.GetValueOrDefault(notification.PackageName) + notification.ItemCount;
        }

        return counts;
    }

    /// <summary>Gets the text of a badge: empty for 0, the number up to <see cref="MaximumShownCount"/>, "9+" beyond.</summary>
    public static string Format(int count) => count switch
    {
        <= 0 => string.Empty,
        > MaximumShownCount => string.Create(CultureInfo.CurrentCulture, $"{MaximumShownCount}+"),
        _ => count.ToString(CultureInfo.CurrentCulture)
    };

    /// <summary>Gets a value indicating whether two counts show the same badges.</summary>
    public static bool AreEqual(IReadOnlyDictionary<string, int> first, IReadOnlyDictionary<string, int> second)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(second);
        return first.Count == second.Count
            && first.All(pair => second.TryGetValue(pair.Key, out var count) && count == pair.Value);
    }
}
