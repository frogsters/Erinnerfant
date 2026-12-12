namespace Erinnerfant.Models;

/// <summary>
/// A launchable app installed on the device that can be offered as a quick-launch tile (issue #38).
/// </summary>
/// <param name="PackageName">Android package name, e.g. <c>com.whatsapp</c>.</param>
/// <param name="DisplayName">Name shown by the system launcher.</param>
/// <param name="IconPath">Path of a cached PNG of the app icon; <c>null</c> if no icon could be read.</param>
public sealed record InstalledAppInfo(string PackageName, string DisplayName, string? IconPath = null)
{
    /// <summary>Gets a value indicating whether a cached icon is available.</summary>
    public bool HasIcon => !string.IsNullOrEmpty(IconPath);
}
