using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Links;

/// <summary><see cref="IDocumentViewer"/> that pushes the in-app document page through <see cref="INavigationService"/>.</summary>
public sealed class DocumentViewer : IDocumentViewer
{
    private readonly INavigationService _navigation;
    private readonly ILogger<DocumentViewer> _logger;

    /// <summary>Initializes a new instance of the <see cref="DocumentViewer"/> class.</summary>
    public DocumentViewer(INavigationService navigation, ILogger<DocumentViewer> logger)
    {
        _navigation = navigation;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> ShowAsync(Uri document, string title)
    {
        ArgumentNullException.ThrowIfNull(document);

        if (!document.IsAbsoluteUri || (document.Scheme != Uri.UriSchemeHttps && document.Scheme != Uri.UriSchemeHttp))
        {
            _logger.LogWarning("Refusing to show non-web document {Uri} in the document viewer", document);
            return false;
        }

        try
        {
            await _navigation.PushAsync(Routes.DocumentViewer, DocumentViewerNavigation.BuildParameters(document, title));
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the in-app document {Uri} failed", document);
            return false;
        }
    }
}
