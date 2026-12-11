using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IPuzzlePhotoSource"/> reading the contact photos of the data pool. Diary or gallery photos join as
/// soon as the data pool offers them.
/// </summary>
public sealed class PuzzlePhotoSource : IPuzzlePhotoSource
{
    private readonly IDataPoolService _dataPool;
    private readonly IRandomProvider _random;
    private readonly ILogger<PuzzlePhotoSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PuzzlePhotoSource"/> class.
    /// </summary>
    public PuzzlePhotoSource(IDataPoolService dataPool, IRandomProvider random, ILogger<PuzzlePhotoSource> logger)
    {
        _dataPool = dataPool;
        _random = random;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PuzzlePhoto> PickAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var photos = (await _dataPool.GetContactsAsync(cancellationToken).ConfigureAwait(false))
                .Where(c => c.IsActive && !string.IsNullOrWhiteSpace(c.PhotoUri))
                .Select(c => c.PhotoUri!)
                .Distinct(StringComparer.Ordinal)
                .ToList();
            if (photos.Count > 0)
            {
                var index = Math.Clamp((int)(_random.NextDouble() * photos.Count), 0, photos.Count - 1);
                return new PuzzlePhoto(photos[index], PuzzlePhotoKind.ContactPhoto);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The data pool is optional for the puzzle: without it a built-in photo is used.
            _logger.LogError(ex, "Reading the contact photos for the picture puzzle failed");
        }

        return GameArt.PickBuiltInPhoto(_random.NextDouble());
    }
}
