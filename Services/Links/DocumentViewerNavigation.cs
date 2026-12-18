namespace Erinnerfant.Services.Links;

/// <summary>Navigation parameter keys and builders for opening a document in the in-app <c>DocumentViewerPage</c> (issue #145).</summary>
public static class DocumentViewerNavigation
{
    /// <summary>Query parameter key for the HTTP(S) document URL.</summary>
    public const string UrlParameter = "url";

    /// <summary>Query parameter key for the page title shown in the header.</summary>
    public const string TitleParameter = "title";

    /// <summary>Builds the query parameters for <see cref="INavigationService.PushAsync"/>.</summary>
    public static Dictionary<string, object> BuildParameters(Uri document, string title)
    {
        ArgumentNullException.ThrowIfNull(document);

        return new Dictionary<string, object>(StringComparer.Ordinal)
        {
            [UrlParameter] = document.AbsoluteUri,
            [TitleParameter] = title ?? string.Empty,
        };
    }
}
