using Erinnerfant.Models.Quiz;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Quiz;

/// <summary>Loads the question catalog asset once, caches it and filters it (issue #44).</summary>
public sealed class QuestionCatalogService : IQuestionCatalogService
{
    private readonly IQuestionCatalogAssetReader _assetReader;
    private readonly ILogger<QuestionCatalogService> _logger;
    private readonly SemaphoreSlim _loadLock = new(1, 1);
    private QuestionCatalog? _catalog;

    /// <summary>Initializes a new instance of the <see cref="QuestionCatalogService"/> class.</summary>
    /// <param name="assetReader">Opens the catalog asset.</param>
    /// <param name="logger">The logger.</param>
    public QuestionCatalogService(IQuestionCatalogAssetReader assetReader, ILogger<QuestionCatalogService> logger)
    {
        _assetReader = assetReader;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<QuestionCatalog> GetCatalogAsync(CancellationToken cancellationToken = default)
    {
        if (_catalog is not null)
        {
            return _catalog;
        }

        await _loadLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_catalog is null)
            {
                _catalog = await LoadAsync(cancellationToken).ConfigureAwait(false);
            }

            return _catalog;
        }
        finally
        {
            _loadLock.Release();
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<CatalogQuestion>> GetQuestionsAsync(
        QuestionTopic? topic = null,
        QuestionDifficulty? difficulty = null,
        QuestionSource? source = null,
        CancellationToken cancellationToken = default)
    {
        var catalog = await GetCatalogAsync(cancellationToken).ConfigureAwait(false);
        return catalog.Questions
            .Where(q => topic is null || q.Topic == topic)
            .Where(q => difficulty is null || q.Difficulty == difficulty)
            .Where(q => source is null || q.Source == source)
            .ToList();
    }

    /// <inheritdoc />
    public async Task<CatalogQuestion?> FindAsync(string id, CancellationToken cancellationToken = default)
    {
        var catalog = await GetCatalogAsync(cancellationToken).ConfigureAwait(false);
        return catalog.Questions.FirstOrDefault(q => string.Equals(q.Id, id, StringComparison.Ordinal));
    }

    private async Task<QuestionCatalog> LoadAsync(CancellationToken cancellationToken)
    {
        try
        {
            await using var stream = await _assetReader.OpenAsync(cancellationToken).ConfigureAwait(false);
            var catalog = await QuestionCatalogParser.ParseAsync(stream, cancellationToken).ConfigureAwait(false);
            _logger.LogInformation("Loaded question catalog {Version} with {Count} questions", catalog.CatalogVersion, catalog.Questions.Count);
            return catalog;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "The question catalog could not be loaded");
            return QuestionCatalog.Empty;
        }
    }
}
