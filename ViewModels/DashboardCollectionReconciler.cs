using System.Collections.ObjectModel;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Updates the bound collections of the start page with the fewest changes (issue #54). A <c>BindableLayout</c> tears
/// down and recreates the visual tree of every item that is replaced or cleared, so keeping unchanged items as the same
/// instances is what keeps the tiles from jumping when the page is reloaded.
/// </summary>
public static class DashboardCollectionReconciler
{
    /// <summary>
    /// Returns <paramref name="candidates"/> with every candidate that shows the same as an item of <paramref name="current"/>
    /// swapped for that existing item, so a reload with unchanged data hands back the very same instances.
    /// </summary>
    /// <typeparam name="T">The item view model.</typeparam>
    /// <param name="current">The items shown so far.</param>
    /// <param name="candidates">The freshly built items in their new order.</param>
    /// <param name="showsSame">Whether two items look and behave the same on the page.</param>
    /// <returns>The items to show.</returns>
    public static List<T> KeepUnchanged<T>(IEnumerable<T> current, IEnumerable<T> candidates, Func<T, T, bool> showsSame)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(showsSame);

        var unused = current.ToList();
        var result = new List<T>();
        foreach (var candidate in candidates)
        {
            var index = unused.FindIndex(existing => showsSame(existing, candidate));
            if (index < 0)
            {
                result.Add(candidate);
                continue;
            }

            result.Add(unused[index]);
            unused.RemoveAt(index);
        }

        return result;
    }

    /// <summary>
    /// Brings <paramref name="target"/> in line with <paramref name="desired"/>, comparing items by reference: items already
    /// in place stay untouched, moved items are moved, and only new or stale items are inserted, replaced or removed.
    /// </summary>
    /// <typeparam name="T">The item type.</typeparam>
    /// <param name="target">The bound collection.</param>
    /// <param name="desired">The items in the order they should be shown.</param>
    /// <returns><c>true</c> if <paramref name="target"/> changed.</returns>
    public static bool Reconcile<T>(ObservableCollection<T> target, IReadOnlyList<T> desired)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(desired);

        var changed = false;
        var i = 0;
        while (i < desired.Count)
        {
            var item = desired[i];
            if (i < target.Count && ReferenceEquals(target[i], item))
            {
                i++;
                continue;
            }

            changed = true;
            var existing = IndexOf(target, item, i + 1);
            var isStale = i < target.Count && !Contains(desired, target[i], i + 1);
            if (isStale && existing >= 0)
            {
                // The item in place is gone and the wanted one follows: removing it lets the rest move up untouched.
                target.RemoveAt(i);
                continue;
            }

            if (existing >= 0)
            {
                target.Move(existing, i);
            }
            else if (isStale)
            {
                target[i] = item;
            }
            else
            {
                target.Insert(i, item);
            }

            i++;
        }

        while (target.Count > desired.Count)
        {
            target.RemoveAt(target.Count - 1);
            changed = true;
        }

        return changed;
    }

    private static int IndexOf<T>(IList<T> items, T item, int start)
        where T : class
    {
        for (var i = start; i < items.Count; i++)
        {
            if (ReferenceEquals(items[i], item))
            {
                return i;
            }
        }

        return -1;
    }

    private static bool Contains<T>(IReadOnlyList<T> items, T item, int start)
        where T : class
    {
        for (var i = start; i < items.Count; i++)
        {
            if (ReferenceEquals(items[i], item))
            {
                return true;
            }
        }

        return false;
    }
}
