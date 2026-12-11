using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Proactive;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// Default <see cref="IPuzzlePhotoSource"/>: collects the photos of all <see cref="IPuzzlePhotoCandidateProvider"/>s,
/// leaves out contact photos and picks one of the newest own photos at random; without own photos one of the offered
/// placeholder scenes, and without any photo a built-in photo is used.
/// </summary>
public sealed class PuzzlePhotoSource : IPuzzlePhotoSource
{
    /// <summary>How many of the newest own photos a round picks from, so the puzzle varies yet stays current.</summary>
    internal const int OwnPhotoVariety = 5;

    private readonly IReadOnlyList<IPuzzlePhotoCandidateProvider> _providers;
    private readonly IRandomProvider _random;
    private readonly ILogger<PuzzlePhotoSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PuzzlePhotoSource"/> class.
    /// </summary>
    public PuzzlePhotoSource(
        IEnumerable<IPuzzlePhotoCandidateProvider> providers,
        IRandomProvider random,
        ILogger<PuzzlePhotoSource> logger)
    {
        _providers = providers.ToList();
        _random = random;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<PuzzlePhoto> PickAsync(CancellationToken cancellationToken = default)
    {
        var roll = _random.NextDouble();
        var candidates = await GetCandidatesAsync(cancellationToken).ConfigureAwait(false);
        var own = candidates.Where(p => p.Kind == PuzzlePhotoKind.DiaryPhoto).Take(OwnPhotoVariety).ToList();
        var choices = own.Count > 0 ? own : candidates.Where(p => p.Kind == PuzzlePhotoKind.BuiltIn).ToList();
        return choices.Count > 0
            ? choices[Math.Clamp((int)(roll * choices.Count), 0, choices.Count - 1)]
            : GameArt.PickBuiltInPhoto(roll);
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
