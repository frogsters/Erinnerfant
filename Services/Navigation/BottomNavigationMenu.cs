using System.Collections.Immutable;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Navigation;

/// <summary>
/// The bottom navigation (issue #98): the fixed start entry followed by up to <see cref="MaxItems"/> entries the admin
/// chooses and orders from <see cref="BottomNavigationItem"/>. Holds the default, the strict reading of a stored choice,
/// the edits and which routes are shown right now; the kiosk mode leaves out the phone.
/// </summary>
public static class BottomNavigationMenu
{
    /// <summary>Preferences key of the stored choice.</summary>
    public const string StorageKey = "navigation.bottomItems";

    /// <summary>Most entries the admin chooses; with the fixed start entry the bar holds five.</summary>
    public const int MaxItems = 4;

    private const char Separator = ',';

    private static readonly IReadOnlyDictionary<string, BottomNavigationItem> ByName =
        Enum.GetValues<BottomNavigationItem>().ToDictionary(i => i.ToString(), StringComparer.Ordinal);

    /// <summary>Gets the choice of a fresh installation: tasks, appointments, lists and phone.</summary>
    public static IReadOnlyList<BottomNavigationItem> Default { get; } =
        ImmutableArray.Create(BottomNavigationItem.Tasks, BottomNavigationItem.Appointments, BottomNavigationItem.Lists, BottomNavigationItem.Phone);

    /// <summary>Gets every entry that can be chosen, in a fixed order.</summary>
    public static IReadOnlyList<BottomNavigationItem> AllItems { get; } = Enum.GetValues<BottomNavigationItem>().ToImmutableArray();

    /// <summary>Gets the shell route an entry opens.</summary>
    public static string GetRoute(BottomNavigationItem item) => item switch
    {
        BottomNavigationItem.Tasks => Routes.Tasks,
        BottomNavigationItem.Diary => Routes.Diary,
        BottomNavigationItem.Appointments => Routes.Appointments,
        BottomNavigationItem.Lists => Routes.Lists,
        BottomNavigationItem.Phone => Routes.PhoneTab,
        BottomNavigationItem.Games => Routes.Games,
        _ => throw new ArgumentOutOfRangeException(nameof(item), item, null)
    };

    /// <summary>Removes unknown and repeated entries and keeps the first <see cref="MaxItems"/>.</summary>
    public static IReadOnlyList<BottomNavigationItem> Normalize(IEnumerable<BottomNavigationItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.Where(Enum.IsDefined).Distinct().Take(MaxItems).ToList().AsReadOnly();
    }

    /// <summary>
    /// Reads a stored choice. Nothing stored gives the default, and so does any value that is not a clean list of known,
    /// different entries within the limit; an empty value is a valid choice of no entry besides the start.
    /// </summary>
    /// <param name="stored">Comma-separated entry names, or <c>null</c>.</param>
    /// <param name="logger">Receives a warning for an invalid value.</param>
    public static IReadOnlyList<BottomNavigationItem> Parse(string? stored, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        if (stored is null)
        {
            return Default;
        }

        var items = new List<BottomNavigationItem>();
        foreach (var name in stored.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (!ByName.TryGetValue(name, out var item) || items.Contains(item))
            {
                logger.LogWarning("Invalid bottom navigation '{Value}' stored for {Key}; using the default", stored, StorageKey);
                return Default;
            }

            items.Add(item);
        }

        if (items.Count > MaxItems)
        {
            logger.LogWarning("Too many bottom navigation entries '{Value}' stored for {Key}; using the default", stored, StorageKey);
            return Default;
        }

        return items.AsReadOnly();
    }

    /// <summary>Gets the value to store for <paramref name="items"/>.</summary>
    public static string Format(IEnumerable<BottomNavigationItem> items) => string.Join(Separator, Normalize(items));

    /// <summary>Gets a value indicating whether <paramref name="items"/> is the default choice in the default order.</summary>
    public static bool IsDefault(IEnumerable<BottomNavigationItem> items) => Normalize(items).SequenceEqual(Default);

    /// <summary>Gets the entries that can still be added to <paramref name="items"/>, in a fixed order.</summary>
    public static IReadOnlyList<BottomNavigationItem> GetAddable(IEnumerable<BottomNavigationItem> items)
    {
        var chosen = Normalize(items);
        return AllItems.Where(i => !chosen.Contains(i)).ToList().AsReadOnly();
    }

    /// <summary>Adds <paramref name="item"/> at the end; nothing changes if it is there already or the bar is full.</summary>
    public static IReadOnlyList<BottomNavigationItem> Add(IEnumerable<BottomNavigationItem> items, BottomNavigationItem item)
    {
        var result = Normalize(items).ToList();
        if (result.Count < MaxItems && !result.Contains(item) && Enum.IsDefined(item))
        {
            result.Add(item);
        }

        return result.AsReadOnly();
    }

    /// <summary>Removes <paramref name="item"/>.</summary>
    public static IReadOnlyList<BottomNavigationItem> Remove(IEnumerable<BottomNavigationItem> items, BottomNavigationItem item) =>
        Normalize(items).Where(i => i != item).ToList().AsReadOnly();

    /// <summary>
    /// Moves <paramref name="item"/> by <paramref name="offset"/> positions, e.g. -1 for one to the left, stopping at either end.
    /// </summary>
    public static IReadOnlyList<BottomNavigationItem> Move(IEnumerable<BottomNavigationItem> items, BottomNavigationItem item, int offset)
    {
        var result = Normalize(items).ToList();
        var from = result.IndexOf(item);
        if (from < 0)
        {
            return result.AsReadOnly();
        }

        var to = Math.Clamp(from + offset, 0, result.Count - 1);
        result.RemoveAt(from);
        result.Insert(to, item);
        return result.AsReadOnly();
    }

    /// <summary>
    /// Gets the routes of the bar from left to right: the start entry, then the chosen entries without the phone while other
    /// apps are not allowed (kiosk mode, issue #52). The bar spreads however many entries remain evenly.
    /// </summary>
    /// <param name="items">The chosen entries.</param>
    /// <param name="externalAppsAllowed">Whether other apps may be offered right now.</param>
    public static IReadOnlyList<string> GetRoutes(IEnumerable<BottomNavigationItem> items, bool externalAppsAllowed) =>
        new[] { Routes.Main }
            .Concat(Normalize(items)
                .Where(i => externalAppsAllowed || i != BottomNavigationItem.Phone)
                .Select(GetRoute))
            .ToList()
            .AsReadOnly();
}
