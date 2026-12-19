namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Opens start-page URL shortcuts in the system browser during normal use, or in the minimal
/// in-app <c>WebShortcutPage</c> while Android screen pinning / kiosk mode is active (issue #160).
/// </summary>
public interface IShortcutLauncher
{
    /// <summary>
    /// Validates and opens <paramref name="rawUrl"/>.
    /// </summary>
    /// <param name="rawUrl">The stored web address.</param>
    /// <param name="title">The visible shortcut title used in the in-app header when in kiosk mode.</param>
    /// <returns><c>true</c> if the shortcut was launched; otherwise <c>false</c>.</returns>
    Task<bool> OpenUrlAsync(string? rawUrl, string? title);
}
