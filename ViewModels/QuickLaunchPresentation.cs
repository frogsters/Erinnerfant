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
}
