using Erinnerfant.Models.Photos;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// The central photo pool of all games and widgets (issue #34). Own photos come from the photos picked into the app
/// and, when allowed, the device gallery: screenshots are left out, the newest come first and the caregiver settings
/// limit how many are included. Contact photos serve contact-based games regardless of their size. Bundled
/// placeholder scenes and comic portraits fill in when too few real photos exist, and real photos always come first.
/// </summary>
public interface IUserPhotoPoolService
{
    /// <summary>Gets own photos, newest first, followed by placeholder scenes if requested and needed.</summary>
    /// <param name="request">How many photos are wanted and how large they must be.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>At most <see cref="OwnPhotoRequest.Count"/> photos; never contact photos or comic portraits. Never throws.</returns>
    Task<IReadOnlyList<PoolPhoto>> GetOwnPhotosAsync(OwnPhotoRequest request, CancellationToken cancellationToken = default);

    /// <summary>Gets contact photos, followed by comic portraits if requested and needed.</summary>
    /// <param name="request">How many photos are wanted.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>At most <see cref="ContactPhotoRequest.Count"/> photos with their display names. Never throws.</returns>
    Task<IReadOnlyList<PoolPhoto>> GetContactPhotosAsync(ContactPhotoRequest request, CancellationToken cancellationToken = default);
}
