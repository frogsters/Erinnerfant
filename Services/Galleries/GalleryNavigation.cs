namespace Erinnerfant.Services.Galleries;

/// <summary>
/// Navigation parameter names and helpers for gallery pages (issue #128).
/// </summary>
public static class GalleryNavigation
{
    /// <summary>Query parameter carrying the identifier of the gallery to open.</summary>
    public const string GalleryIdParameter = "galleryId";

    /// <summary>Optional query parameter carrying the identifier of the photo to display first.</summary>
    public const string PhotoIdParameter = "photoId";

    /// <summary>Creates the navigation dictionary for opening a gallery (and optionally a specific photo).</summary>
    public static Dictionary<string, object> CreateParameters(Guid galleryId, Guid? photoId = null)
    {
        var parameters = new Dictionary<string, object>
        {
            [GalleryIdParameter] = galleryId.ToString("D")
        };
        if (photoId.HasValue)
        {
            parameters[PhotoIdParameter] = photoId.Value.ToString("D");
        }

        return parameters;
    }

    /// <summary>Parses a <see cref="Guid"/> parameter passed either as a <see cref="Guid"/> or as a string.</summary>
    public static bool TryReadGuid(IDictionary<string, object> query, string key, out Guid value)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.TryGetValue(key, out var raw))
        {
            if (raw is Guid guid)
            {
                value = guid;
                return true;
            }

            if (raw is string text && Guid.TryParse(text, out var parsed))
            {
                value = parsed;
                return true;
            }
        }

        value = Guid.Empty;
        return false;
    }
}
