using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// Maps the ordered quick-launch package names (issue #38) to and from one stored preference value.
/// </summary>
public static partial class QuickLaunchAppSettingsStorage
{
    /// <summary>Key of the stored package names.</summary>
    public const string PackagesKey = "quickLaunch.packages";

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

    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_]*(\.[A-Za-z][A-Za-z0-9_]*)+$", RegexOptions.CultureInvariant)]
    private static partial Regex PackageNamePattern();
}
