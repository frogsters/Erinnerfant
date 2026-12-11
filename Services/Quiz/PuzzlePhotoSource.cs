using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IPuzzlePhotoSource"/>: collects the photos of all <see cref="IPuzzlePhotoCandidateProvider"/>s,
/// leaves out contact photos, and takes the first of them in random order that reaches
/// <see cref="PhotoSize.MinimumPuzzleSide"/> on both sides; without one a built-in photo is used.
/// </summary>
public sealed class PuzzlePhotoSource : IPuzzlePhotoSource
{
    /// <summary>The most photos measured for one round, so a pool of tiny photos cannot delay the start.</summary>
    private const int MaxProbes = 8;

    private readonly IReadOnlyList<IPuzzlePhotoCandidateProvider> _providers;
    private readonly IImageSizeReader _sizes;
    private readonly IRandomProvider _random;
    private readonly ILogger<PuzzlePhotoSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PuzzlePhotoSource"/> class.
    /// </summary>
    public PuzzlePhotoSource(
        IEnumerable<IPuzzlePhotoCandidateProvider> providers,
        IImageSizeReader sizes,
        IRandomProvider random,
        ILogger<PuzzlePhotoSource> logger)
    {
        _providers = providers.ToList();
        _sizes = sizes;
        _random = random;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PuzzlePhoto> PickAsync(CancellationToken cancellationToken = default)
    {
        var roll = _random.NextDouble();
        var candidates = await GetCandidatesAsync(cancellationToken).ConfigureAwait(false);
        if (candidates.Count > 0)
        {
            var start = Math.Clamp((int)(roll * candidates.Count), 0, candidates.Count - 1);
            for (var i = 0; i < Math.Min(candidates.Count, MaxProbes); i++)
            {
                var candidate = candidates[(start + i) % candidates.Count];
                var size = await _sizes.ReadAsync(candidate.Source, cancellationToken).ConfigureAwait(false);
                if (size is { IsLargeEnoughForPuzzle: true })
                {
                    return candidate;
                }
            }
        }

        return GameArt.PickBuiltInPhoto(roll);
    }

    private async Task<IReadOnlyList<PuzzlePhoto>> GetCandidatesAsync(CancellationToken cancellationToken)
    {
        var candidates = new List<PuzzlePhoto>();
        foreach (var provider in _providers)
        {
            try
            {
                candidates.AddRange(await provider.GetCandidatesAsync(cancellationToken).ConfigureAwait(false));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // A photo source is optional for the puzzle: without it a built-in photo is used.
                _logger.LogError(ex, "Reading the photos of {Provider} for the picture puzzle failed", provider.GetType().Name);
            }
        }

        return candidates
            .Where(p => p.Kind != PuzzlePhotoKind.ContactPhoto && !string.IsNullOrWhiteSpace(p.Source))
            .DistinctBy(p => p.Source, StringComparer.Ordinal)
            .ToList();
    }
}
