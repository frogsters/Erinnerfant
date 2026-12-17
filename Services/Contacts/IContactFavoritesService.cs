namespace Erinnerfant.Services.Contacts;

/// <summary>
/// The favorites among the stored contacts (issue #119): only they appear on the start page. The admin marks them in the
/// contact editor or in the start page settings; contacts added later are no favorites until then.
/// </summary>
public interface IContactFavoritesService
{
    /// <summary>Gets the ids of the favorites.</summary>
    IReadOnlySet<Guid> FavoriteIds { get; }

    /// <summary>
    /// Runs the one-time migration of an update, if it is still due: the contacts the start page showed before become the
    /// favorites, so it does not turn empty. Cheap once done; safe to call before every use of <see cref="FavoriteIds"/>.
    /// </summary>
    Task EnsureMigratedAsync();

    /// <summary>Gets a value indicating whether a contact is a favorite.</summary>
    bool IsFavorite(Guid contactId);

    /// <summary>Marks a contact as favorite or removes the mark.</summary>
    void SetFavorite(Guid contactId, bool isFavorite);
}
