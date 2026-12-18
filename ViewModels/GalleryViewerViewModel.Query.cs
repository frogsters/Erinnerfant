using Erinnerfant.Services.Galleries;

namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="GalleryViewerViewModel"/>, kept apart to keep the rest MAUI-free (issue #128).</summary>
public sealed partial class GalleryViewerViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (!GalleryNavigation.TryReadGuid(query, GalleryNavigation.GalleryIdParameter, out var galleryId))
        {
            return;
        }

        Guid? photoId = GalleryNavigation.TryReadGuid(query, GalleryNavigation.PhotoIdParameter, out var parsedPhotoId)
            ? parsedPhotoId
            : null;
        Initialize(galleryId, photoId);
    }
}
