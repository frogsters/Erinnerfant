using Erinnerfant.Data;
using Erinnerfant.Models.Galleries;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Galleries;

/// <summary>
/// Default <see cref="IPhotoViewTracker"/> enforcing the agreed familiarity rules (issues #138, #141):
/// minimum 3 seconds visible in the gallery viewer, 10-minute debounce per photo, 3 counted views to qualify.
/// </summary>
public sealed class PhotoViewTracker : IPhotoViewTracker
{
    /// <summary>Minimum continuous display duration in the gallery viewer before a view counts.</summary>
    public static readonly TimeSpan MinimumViewDuration = TimeSpan.FromSeconds(3);

    /// <summary>Minimum time between two counted views of the same photo.</summary>
    public static readonly TimeSpan DebounceWindow = TimeSpan.FromMinutes(10);

    /// <summary>Default number of counted gallery views before a photo is considered known.</summary>
    public const int DefaultMinimumViewsForRiddle = 3;

    private readonly IPhotoViewRepository _repository;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<PhotoViewTracker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhotoViewTracker"/> class.
    /// </summary>
    public PhotoViewTracker(
        IPhotoViewRepository repository,
        TimeProvider timeProvider,
        ILogger<PhotoViewTracker> logger)
    {
        _repository = repository;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> RecordGalleryViewAsync(Guid photoId, TimeSpan visibleDuration, CancellationToken cancellationToken = default)
    {
        if (photoId == Guid.Empty || visibleDuration < MinimumViewDuration)
        {
            return false;
        }

        try
        {
            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var record = await _repository.GetAsync(photoId, cancellationToken).ConfigureAwait(false);
            if (record is null)
            {
                record = new PhotoViewRecord
                {
                    PhotoId = photoId,
                    ViewCount = 1,
                    FirstViewedAtUtc = now,
                    LastViewedAtUtc = now
                };
                await _repository.SaveAsync(record, cancellationToken).ConfigureAwait(false);
                return true;
            }

            if (record.LastViewedAtUtc is { } last && now - last < DebounceWindow)
            {
                return false;
            }

            record.ViewCount++;
            record.FirstViewedAtUtc ??= now;
            record.LastViewedAtUtc = now;
            await _repository.SaveAsync(record, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Recording gallery view for photo {PhotoId} failed", photoId);
            return false;
        }
    }

    /// <inheritdoc />
    public Task ExcludeFromRiddleAsync(Guid photoId, CancellationToken cancellationToken = default) =>
        _repository.SetExcludedFromRiddleAsync(photoId, isExcluded: true, cancellationToken);

    /// <inheritdoc />
    public Task IncludeInRiddleAsync(Guid photoId, CancellationToken cancellationToken = default) =>
        _repository.SetExcludedFromRiddleAsync(photoId, isExcluded: false, cancellationToken);
}
