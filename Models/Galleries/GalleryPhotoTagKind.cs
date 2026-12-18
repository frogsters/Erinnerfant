namespace Erinnerfant.Models.Galleries;

/// <summary>
/// Whether a <see cref="GalleryPhotoTag"/> names a person or a place (issue #140).
/// </summary>
public enum GalleryPhotoTagKind
{
    /// <summary>A person visible on the photo.</summary>
    Person = 0,

    /// <summary>A place where the photo was taken or that it shows.</summary>
    Place = 1
}
