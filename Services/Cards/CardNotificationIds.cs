using System.Text;
using Erinnerfant.Models;

namespace Erinnerfant.Services.Cards;

/// <summary>
/// Pure rules for the Android notification id of a <see cref="ProactiveCard"/> (issue #86). A card with a source key
/// gets an id derived from that key, so a renewed card replaces its own notification instead of adding another one;
/// a card without a key falls back to its own id.
/// </summary>
public static class CardNotificationIds
{
    private const uint OffsetBasis = 2166136261;
    private const uint Prime = 16777619;

    /// <summary>Gets the id under which the notification of <paramref name="card"/> is posted and cancelled.</summary>
    /// <remarks>Stable across processes and app starts, so a background worker and the app address the same notification.</remarks>
    public static int For(ProactiveCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return string.IsNullOrWhiteSpace(card.SourceKey) ? FromCardId(card.Id) : FromKey(card.SourceKey);
    }

    /// <summary>
    /// Gets every id the notification of <paramref name="card"/> may have been posted under, including the id derived
    /// from the card id that earlier versions used, so such a notification is still removed after an update.
    /// </summary>
    public static IReadOnlyList<int> AllFor(ProactiveCard card)
    {
        ArgumentNullException.ThrowIfNull(card);
        var current = For(card);
        var legacy = FromCardId(card.Id);
        return current == legacy ? [current] : [current, legacy];
    }

    private static int FromCardId(Guid cardId) => BitConverter.ToInt32(cardId.ToByteArray(), 0);

    // FNV-1a: unlike string.GetHashCode it is the same in every process.
    private static int FromKey(string key)
    {
        var hash = OffsetBasis;
        foreach (var value in Encoding.UTF8.GetBytes(key))
        {
            hash = unchecked((hash ^ value) * Prime);
        }

        return unchecked((int)hash);
    }
}
