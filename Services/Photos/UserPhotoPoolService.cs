using Erinnerfant.Models.Photos;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Galleries;
using Erinnerfant.Services.Quiz;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Photos;

/// <summary>
/// Default <see cref="IUserPhotoPoolService"/> combining the picked photos and the address book
/// with the bundled fallback photos.
/// </summary>
public sealed class UserPhotoPoolService : IUserPhotoPoolService
{
    /// <summary>The most photo headers read per request, so a pool of small photos cannot delay a game.</summary>
    private const int MaxSizeReads = 24;

    private readonly ISettingsService _settings;
    private readonly IPickedPhotoStore _picked;
    private readonly IContactService _contacts;
    private readonly IImageSizeReader _sizes;
    private readonly IPhotoGalleryService? _galleries;
    private readonly ILogger<UserPhotoPoolService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="UserPhotoPoolService"/> class.
    /// </summary>
    public UserPhotoPoolService(
        ISettingsService settings,
        IPickedPhotoStore picked,
        IContactService contacts,
        IImageSizeReader sizes,
        ILogger<UserPhotoPoolService> logger,
        IPhotoGalleryService? galleries = null)
    {
        _settings = settings;
        _picked = picked;
        _contacts = contacts;
        _sizes = sizes;
        _galleries = galleries;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PoolPhoto>> GetOwnPhotosAsync(OwnPhotoRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var photos = new List<PoolPhoto>();
        if (request.Count <= 0)
        {
            return photos;
        }

        var sizeReads = 0;
        foreach (var candidate in await GetOwnCandidatesAsync(cancellationToken).ConfigureAwait(false))
        {
            if (photos.Count >= request.Count)
            {
                break;
            }

            if (request.MinimumSide > 0)
            {
                if (!candidate.HasKnownSize && sizeReads++ >= MaxSizeReads)
                {
                    break;
                }

                var size = candidate.HasKnownSize
                    ? new PhotoSize(candidate.Width, candidate.Height)
                    : await _sizes.ReadAsync(candidate.Source, cancellationToken).ConfigureAwait(false);
                if (size is not { } known || known.Width < request.MinimumSide || known.Height < request.MinimumSide)
                {
                    continue;
                }
            }

            photos.Add(new PoolPhoto(candidate.Source, PoolPhotoKind.OwnPhoto, AddedAt: candidate.AddedAt, Caption: candidate.Caption));
        }

        if (request.FillWithPlaceholders && request.MinimumSide <= BundledPhotos.PlaceholderSide)
        {
            photos.AddRange(BundledPhotos.PlaceholderPhotos
                .Take(request.Count - photos.Count)
                .Select(source => new PoolPhoto(source, PoolPhotoKind.PlaceholderPhoto)));
        }

        return photos;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<PoolPhoto>> GetContactPhotosAsync(ContactPhotoRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var photos = new List<PoolPhoto>();
        if (request.Count <= 0)
        {
            return photos;
        }

        try
        {
            var contacts = await _contacts.GetContactsAsync().ConfigureAwait(false);
            photos.AddRange(contacts
                .Where(c => c.IsActive && !string.IsNullOrWhiteSpace(c.PhotoUri))
                .OrderByDescending(c => c.LastCalledAtUtc ?? DateTime.MinValue)
                .ThenBy(c => c.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .DistinctBy(c => c.PhotoUri, StringComparer.Ordinal)
                .Take(request.Count)
                .Select(c => new PoolPhoto(c.PhotoUri!, PoolPhotoKind.ContactPhoto, c.DisplayName)));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the contact photos for the photo pool failed");
        }

        if (request.FillWithComicPortraits)
        {
            photos.AddRange(BundledPhotos.ComicPortraits
                .Take(request.Count - photos.Count)
                .Select(p => new PoolPhoto(p.Source, PoolPhotoKind.ComicPortrait, p.DisplayName)));
        }

        return photos;
    }

    private async Task<IReadOnlyList<PhotoCandidate>> GetOwnCandidatesAsync(CancellationToken cancellationToken)
    {
        var settings = _settings.Current;
        var limit = PhotoPoolSize.ToLimit(settings.PhotoPoolSize);
        var candidates = new List<PhotoCandidate>();
        try
        {
            candidates.AddRange(await _picked.GetAllAsync(cancellationToken).ConfigureAwait(false));
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the picked photos for the photo pool failed");
        }

        if (_galleries is not null)
        {
            try
            {
                var galleryPhotos = await _galleries.GetGamePhotosAsync(cancellationToken).ConfigureAwait(false);
                foreach (var item in galleryPhotos)
                {
                    var caption = string.IsNullOrWhiteSpace(item.Photo.Caption) ? null : item.Photo.Caption.Trim();
                    candidates.Add(new PhotoCandidate(
                        item.FilePath,
                        Path.GetFileName(item.FilePath),
                        null,
                        new DateTimeOffset(DateTime.SpecifyKind(item.Photo.AddedAtUtc, DateTimeKind.Utc)),
                        Caption: caption));
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _logger.LogError(ex, "Reading the game-enabled gallery photos for the photo pool failed");
            }
        }

        return PhotoPoolSelector.SelectNewest(candidates, limit);
    }
}
