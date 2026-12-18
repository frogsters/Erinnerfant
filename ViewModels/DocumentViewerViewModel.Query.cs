using Erinnerfant.Services.Links;

namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="DocumentViewerViewModel"/>, kept apart to keep the rest MAUI-free (issue #145).</summary>
public sealed partial class DocumentViewerViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        Uri? document = null;
        if (query.TryGetValue(DocumentViewerNavigation.UrlParameter, out var urlObj)
            && urlObj is string rawUrl
            && Uri.TryCreate(rawUrl, UriKind.Absolute, out var parsed))
        {
            document = parsed;
        }

        var title = query.TryGetValue(DocumentViewerNavigation.TitleParameter, out var t) ? t as string : null;
        Initialize(document, title);
    }
}
