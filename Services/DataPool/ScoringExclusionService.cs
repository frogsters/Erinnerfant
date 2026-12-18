using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Services.Knowledge;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.DataPool;

/// <summary>
/// Default <see cref="IScoringExclusionService"/> on the <see cref="IScoringExclusionRepository"/>.
/// </summary>
public sealed class ScoringExclusionService : IScoringExclusionService
{
    private readonly IScoringExclusionRepository _repository;
    private readonly IKnowledgeWriter? _knowledgeWriter;
    private readonly ILogger<ScoringExclusionService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ScoringExclusionService"/> class.
    /// </summary>
    public ScoringExclusionService(IScoringExclusionRepository repository, ILogger<ScoringExclusionService> logger, IKnowledgeWriter? knowledgeWriter = null)
    {
        _repository = repository;
        _logger = logger;
        _knowledgeWriter = knowledgeWriter;
    }

    /// <inheritdoc />
    public bool CanExclude(DataPoolEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.RecordKind is not null;
    }

    /// <inheritdoc />
    public async Task<bool> SetExcludedAsync(DataPoolEntry entry, bool isExcluded)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (entry.RecordKind is not { } kind)
        {
            _logger.LogWarning("{Kind} entries cannot be excluded from scoring", entry.Kind);
            return false;
        }

        try
        {
            var stored = await _repository.SetExcludedAsync(kind, entry.SourceEntityId, isExcluded);
            if (stored)
            {
                _logger.LogInformation("{Kind} record {Id} {Action} scoring", kind, entry.SourceEntityId, isExcluded ? "excluded from" : "included in");
                if (isExcluded && _knowledgeWriter is not null)
                {
                    var knowledgeSource = kind switch
                    {
                        ScoredRecordKind.Event => (KnowledgeSourceKind?)KnowledgeSourceKind.Diary,
                        ScoredRecordKind.Call => KnowledgeSourceKind.Calls,
                        ScoredRecordKind.PlaceVisit => KnowledgeSourceKind.Places,
                        _ => null
                    };
                    if (knowledgeSource.HasValue)
                    {
                        await _knowledgeWriter.RemoveAsync(knowledgeSource.Value, entry.SourceEntityId).ConfigureAwait(false);
                    }
                }
            }
            else
            {
                _logger.LogWarning("{Kind} record {Id} not found for the scoring flag", kind, entry.SourceEntityId);
            }

            return stored;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Setting the scoring flag of {Kind} record {Id} failed", kind, entry.SourceEntityId);
            return false;
        }
    }
}
