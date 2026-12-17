using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps the ordered quick-launch package names (issue #38) and the favorites among them (issue #65) to and from stored
/// preference values.
/// </summary>
public static partial class QuickLaunchAppSettingsStorage
{
    /// <summary>Key of the stored package names.</summary>
    public const string PackagesKey = "quickLaunch.packages";

    /// <summary>
    /// Key of the stored favorites shown on the start page (issue #65). The key is additive: while it was never written,
    /// e.g. right after the update from a version without favorites, every approved app counts as a favorite.
    /// </summary>
    public const string FavoritesKey = "quickLaunch.favorites";

    /// <summary>Key of the switch of the notification badges on the app tiles (issue #65); missing means on.</summary>
    public const string ShowBadgesKey = "quickLaunch.showBadges";

    private const char Separator = ',';

    /// <summary>Gets a value indicating whether <paramref name="packageName"/> is a well-formed Android package name.</summary>
    public static bool IsValidPackageName(string? packageName) =>
        !string.IsNullOrWhiteSpace(packageName) && PackageNamePattern().IsMatch(packageName);

    /// <summary>Keeps the valid package names in their order and drops duplicates.</summary>
    /// <param name="packageNames">Package names as chosen or stored.</param>
    /// <param name="logger">Receives a warning for every invalid name; optional.</param>
    public static IReadOnlyList<string> Normalize(IEnumerable<string> packageNames, ILogger? logger = null)
    {
        ArgumentNullException.ThrowIfNull(packageNames);
        var result = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var raw in packageNames)
        {
            var name = raw?.Trim();
            if (!IsValidPackageName(name))
            {
                logger?.LogWarning("Ignoring invalid quick-launch package name '{Value}'", raw);
                continue;
            }

            if (seen.Add(name!))
            {
                result.Add(name!);
            }
        }

        return result;
    }

    /// <summary>Gets the value to store for <paramref name="packageNames"/>.</summary>
    public static string ToStoredValue(IEnumerable<string> packageNames) => string.Join(Separator, Normalize(packageNames));

    /// <summary>Reads the package names from a stored value; a missing value means no apps are chosen.</summary>
    public static IReadOnlyList<string> FromStoredValue(string? stored, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        return string.IsNullOrWhiteSpace(stored)
            ? []
            : Normalize(stored.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), logger);
    }

    /// <summary>Keeps the favorites that are approved apps, in the order of <paramref name="packageNames"/>.</summary>
    /// <param name="packageNames">The approved package names in their order.</param>
    /// <param name="favorites">The package names marked as favorites.</param>
    public static IReadOnlyList<string> RestrictToApproved(IReadOnlyList<string> packageNames, IEnumerable<string> favorites)
    {
        ArgumentNullException.ThrowIfNull(packageNames);
        ArgumentNullException.ThrowIfNull(favorites);
        var marked = favorites.ToHashSet(StringComparer.Ordinal);
        return packageNames.Where(marked.Contains).ToList();
    }

    /// <summary>
    /// Reads the favorites among <paramref name="packageNames"/>. A <c>null</c> value means the favorites were never saved,
    /// so every approved app stays on the start page and nothing disappears after the update (issue #65); an empty value
    /// means no favorites.
    /// </summary>
    public static IReadOnlyList<string> FavoritesFromStoredValue(string? stored, IReadOnlyList<string> packageNames, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(packageNames);
        return stored is null ? packageNames : RestrictToApproved(packageNames, FromStoredValue(stored, logger));
    }

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$", RegexOptions.CultureInvariant)]
    private static partial Regex PackageNamePattern();
}
