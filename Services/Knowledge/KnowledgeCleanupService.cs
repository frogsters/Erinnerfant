using Erinnerfant.Data;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Knowledge;

/// <summary>
/// Default <see cref="IKnowledgeCleanupService"/> following the daily guard pattern of raw data retention (issue #139).
/// </summary>
public sealed class KnowledgeCleanupService : IKnowledgeCleanupService
{
    /// <summary>Minimum interval between automatic cleanup runs.</summary>
    public static readonly TimeSpan CleanupInterval = TimeSpan.FromHours(24);

    private readonly IKnowledgeRepository _repository;
    private readonly IKnowledgeStateStore _state;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<KnowledgeCleanupService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="KnowledgeCleanupService"/> class.
    /// </summary>
    public KnowledgeCleanupService(
        IKnowledgeRepository repository,
        IKnowledgeStateStore state,
        TimeProvider timeProvider,
        ILogger<KnowledgeCleanupService> logger)
    {
        _repository = repository;
        _state = state;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public async Task<int> RunIfDueAsync(CancellationToken cancellationToken = default)
    {
        var now = UtcNow;
        if (_state.LastCleanupUtc is { } last && now - last < CleanupInterval)
        {
            return 0;
        }

        return await RunAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<int> RunAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var now = UtcNow;
            var deleted = await _repository.DeleteExpiredAsync(now, cancellationToken).ConfigureAwait(false);
            _state.LastCleanupUtc = now;
            if (deleted > 0)
            {
                _logger.LogInformation("Purged {Count} expired knowledge entries", deleted);
            }

            return deleted;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Cleaning up expired knowledge entries failed");
            return 0;
        }
    }
}
