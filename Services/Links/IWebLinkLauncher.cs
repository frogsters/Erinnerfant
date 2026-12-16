namespace Erinnerfant.Services.Links;

/// <summary>Opens public web pages, such as the privacy policy, in the browser of the device (issue #102).</summary>
public interface IWebLinkLauncher
{
    /// <summary>Opens <paramref name="uri"/> in the browser.</summary>
    /// <returns><see langword="true"/> if a browser opened the page; never throws.</returns>
    Task<bool> OpenAsync(Uri uri);
}
