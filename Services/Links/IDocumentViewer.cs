namespace Erinnerfant.Services.Links;

/// <summary>
/// Shows a public web document, such as the privacy policy, on a page inside Erinnerfant (issue #145).
/// Unlike <see cref="IWebLinkLauncher"/> it never opens another app, so a pinned kiosk mode stays closed.
/// </summary>
public interface IDocumentViewer
{
    /// <summary>Opens <paramref name="document"/> in the in-app document page with <paramref name="title"/> in the header.</summary>
    /// <returns><see langword="true"/> if the page was opened; never throws.</returns>
    Task<bool> ShowAsync(Uri document, string title);
}
