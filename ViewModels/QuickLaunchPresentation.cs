using System.Globalization;

namespace Erinnerfant.ViewModels;

/// <summary>Shared presentation of quick-launch apps (issue #38).</summary>
public static class QuickLaunchPresentation
{
    /// <summary>Gets the first letter of <paramref name="name"/>, shown instead of a missing app icon.</summary>
    public static string GetInitial(string? name)
    {
        var trimmed = name?.Trim();
        return string.IsNullOrEmpty(trimmed)
            ? "?"
            : StringInfo.GetNextTextElement(trimmed).ToUpper(CultureInfo.CurrentCulture);
    }

    /// <summary>
    /// Gets a value indicating whether the app name <paramref name="name"/> matches the typed <paramref name="search"/>: an
    /// empty search matches every app, otherwise the name contains it, ignoring case (issue #65).
    /// </summary>
    public static bool MatchesName(string name, string? search) =>
        string.IsNullOrWhiteSpace(search) || name.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase);

    /// <summary>Gets the comparer that sorts app names alphabetically (A–Z) in the current culture, ignoring case (issue #65).</summary>
    public static StringComparer NameComparer => StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true);
}
