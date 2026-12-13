using System.Collections.Immutable;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Dashboard;

/// <summary>
/// Order of the start page sections (issue #72): the default, tolerant reading of a stored order and moving one section.
/// Unknown or repeated names are dropped and sections missing from a stored order are appended in their default order, so
/// sections of later app versions show up without breaking an existing choice.
/// </summary>
public static class DashboardSectionOrder
{
    /// <summary>Preferences key of the stored order.</summary>
    public const string StorageKey = "dashboard.sectionOrder";

    private const char Separator = ',';

    private static readonly IReadOnlyDictionary<string, DashboardSection> ByName =
        Enum.GetValues<DashboardSection>().ToDictionary(s => s.ToString(), StringComparer.Ordinal);

    /// <summary>Gets the order of a fresh installation, the one of the start page before issue #72.</summary>
    public static IReadOnlyList<DashboardSection> Default { get; } = Enum.GetValues<DashboardSection>().ToImmutableArray();

    /// <summary>Removes repeated sections and appends the missing ones in their default order.</summary>
    public static IReadOnlyList<DashboardSection> Normalize(IEnumerable<DashboardSection> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        var result = order.Where(Enum.IsDefined).Distinct().ToList();
        result.AddRange(Default.Where(s => !result.Contains(s)));
        return result.AsReadOnly();
    }

    /// <summary>Gets the order stored as <paramref name="stored"/>, or the default for nothing stored.</summary>
    /// <param name="stored">Comma-separated section names.</param>
    /// <param name="logger">Receives a warning for every unknown name.</param>
    public static IReadOnlyList<DashboardSection> Parse(string? stored, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(logger);
        if (string.IsNullOrWhiteSpace(stored))
        {
            return Default;
        }

        var sections = new List<DashboardSection>();
        foreach (var name in stored.Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (ByName.TryGetValue(name, out var section))
            {
                sections.Add(section);
            }
            else
            {
                logger.LogWarning("Ignoring unknown start page section '{Value}' stored for {Key}", name, StorageKey);
            }
        }

        return Normalize(sections);
    }

    /// <summary>Gets the value to store for <paramref name="order"/>.</summary>
    public static string Format(IEnumerable<DashboardSection> order) => string.Join(Separator, Normalize(order));

    /// <summary>Gets a value indicating whether <paramref name="order"/> is the default order.</summary>
    public static bool IsDefault(IEnumerable<DashboardSection> order) => Normalize(order).SequenceEqual(Default);

    /// <summary>
    /// Moves <paramref name="section"/> by <paramref name="offset"/> positions, e.g. -1 for one up, stopping at either end.
    /// </summary>
    public static IReadOnlyList<DashboardSection> Move(IEnumerable<DashboardSection> order, DashboardSection section, int offset)
    {
        var result = Normalize(order).ToList();
        var from = result.IndexOf(section);
        if (from < 0)
        {
            return result.AsReadOnly();
        }

        var to = Math.Clamp(from + offset, 0, result.Count - 1);
        result.RemoveAt(from);
        result.Insert(to, section);
        return result.AsReadOnly();
    }
}
