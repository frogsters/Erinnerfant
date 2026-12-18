using Erinnerfant.Services.Galleries;

namespace Erinnerfant.ViewModels;

/// <summary>Shell navigation part of <see cref="GalleryEditViewModel"/>, kept apart to keep the rest MAUI-free (issue #128).</summary>
public sealed partial class GalleryEditViewModel : IQueryAttributable
{
    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (GalleryNavigation.TryReadGuid(query, GalleryNavigation.GalleryIdParameter, out var galleryId))
        {
            Initialize(galleryId);
        }
    }
}
