using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Knowledge;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// Default <see cref="IProactiveWorkerService"/>. Every run asks all producers in <see cref="ProactiveProducerPriority"/>
/// order, retires cards no longer due, and delivers new cards through <see cref="ICardService"/> while the budget lasts.
/// </summary>
/// <remarks>
/// The budget comes from the persisted <see cref="ProactiveDelivery"/> ledger, so it holds across app restarts. Only
/// cards whose source key was never published count as new; a card the user dismissed or parked is never re-delivered.
/// A candidate that renews its card (issue #86) is the exception: an existing card of its key takes the new content and
/// is announced again, so a repeated reminder replaces the earlier one.
/// A category with a card dismissed today is left alone for the rest of the local day.
/// </remarks>
public sealed class ProactiveWorkerService : IProactiveWorkerService
{
    private readonly IReadOnlyList<IProactiveCardProducer> _producers;
    private readonly ICardService _cards;
    private readonly IProactiveDeliveryRepository _deliveries;
    private readonly ISettingsService _settings;
    private readonly ProactiveWorkerOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly IKnowledgeCleanupService? _knowledgeCleanup;
    private readonly IKnowledgeBackfillService? _knowledgeBackfill;
    private readonly ILogger<ProactiveWorkerService> _logger;
    private readonly SemaphoreSlim _runLock = new(1, 1);

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveWorkerService"/> class.
    /// </summary>
    public ProactiveWorkerService(
        IEnumerable<IProactiveCardProducer> producers,
        ICardService cards,
        IProactiveDeliveryRepository deliveries,
        ISettingsService settings,
        ProactiveWorkerOptions options,
        TimeProvider timeProvider,
        ILogger<ProactiveWorkerService> logger,
        IKnowledgeCleanupService knowledgeCleanup,
        IKnowledgeBackfillService knowledgeBackfill)
        : this(producers, cards, deliveries, settings, options, timeProvider, logger)
    {
        _knowledgeCleanup = knowledgeCleanup;
        _knowledgeBackfill = knowledgeBackfill;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveWorkerService"/> class without optional knowledge housekeeping.
    /// </summary>
    public ProactiveWorkerService(
        IEnumerable<IProactiveCardProducer> producers,
        ICardService cards,
        IProactiveDeliveryRepository deliveries,
        ISettingsService settings,
        ProactiveWorkerOptions options,
        TimeProvider timeProvider,
        ILogger<ProactiveWorkerService> logger)
    {
        ArgumentNullException.ThrowIfNull(producers);
        _producers = producers.OrderBy(p => p.Priority).ToList();
        _cards = cards;
        _deliveries = deliveries;
        _settings = settings;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ProactiveRunResult> RunAsync(CancellationToken cancellationToken = default)
    {
        if (!await _runLock.WaitAsync(0, CancellationToken.None).ConfigureAwait(false))
        {
            return ProactiveRunResult.AlreadyRunning;
        }

        try
        {
            return await RunExclusiveAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            _logger.LogDebug("Proactive worker run was cancelled");
            return new ProactiveRunResult(ProactiveRunOutcome.Failed);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Proactive worker run failed");
            return new ProactiveRunResult(ProactiveRunOutcome.Failed);
        }
        finally
        {
            _runLock.Release();
        }
    }

    private async Task<ProactiveRunResult> RunExclusiveAsync(CancellationToken cancellationToken)
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var nowLocal = _timeProvider.GetLocalNow().DateTime;
        var today = DateOnly.FromDateTime(nowLocal);
        var dayStartUtc = DataPoolTime.ToUtc(today.ToDateTime(TimeOnly.MinValue), _timeProvider.LocalTimeZone);

        await _deliveries.PurgeBeforeAsync(nowUtc - _options.DeliveryRetention).ConfigureAwait(false);
        if (_knowledgeBackfill is not null)
        {
            await _knowledgeBackfill.RunIfNeededAsync(cancellationToken).ConfigureAwait(false);
        }

        if (_knowledgeCleanup is not null)
        {
            await _knowledgeCleanup.RunIfDueAsync(cancellationToken).ConfigureAwait(false);
        }
        var recent = await _deliveries.GetSinceAsync(Min(nowUtc - _options.RotationWindow, dayStartUtc)).ConfigureAwait(false);
        var dismissedToday = (await _cards.GetDismissedSinceAsync(dayStartUtc).ConfigureAwait(false))
            .Select(c => c.CardType)
            .ToHashSet();

        var isQuiet = ProactiveSchedule.IsQuietTime(TimeOnly.FromDateTime(nowLocal), QuietHours.For(_settings.Current.QuietHours));
        var budget = isQuiet ? 0 : ProactiveSchedule.GetRemainingBudget(nowUtc, dayStartUtc, recent.Select(d => d.DeliveredAtUtc), _options);
        var context = new ProactiveContext(nowUtc, today, recent, _settings.Current);

        var delivered = 0;
        foreach (var producer in _producers)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var production = await ProduceSafeAsync(producer, context, cancellationToken).ConfigureAwait(false);
            if (production is null)
            {
                continue;
            }

            await _cards.RetireAsync(producer.CardType, production.CurrentSourceKeys).ConfigureAwait(false);
            if (dismissedToday.Contains(producer.CardType))
            {
                _logger.LogDebug("{CardType} hints rest for today after a dismiss", producer.CardType);
                continue;
            }

            delivered += await DeliverAsync(production.Candidates, budget - delivered, nowUtc, cancellationToken).ConfigureAwait(false);
        }

        var outcome = delivered > 0 ? ProactiveRunOutcome.Completed
            : isQuiet ? ProactiveRunOutcome.QuietHours
            : budget == 0 ? ProactiveRunOutcome.BudgetExhausted
            : ProactiveRunOutcome.Completed;
        _logger.LogInformation("Proactive worker run: {Outcome}, {Delivered} delivered, budget {Budget}", outcome, delivered, budget);
        return new ProactiveRunResult(outcome, delivered);
    }

    private async Task<ProactiveProduction?> ProduceSafeAsync(IProactiveCardProducer producer, ProactiveContext context, CancellationToken cancellationToken)
    {
        try
        {
            return await producer.ProduceAsync(context, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // One failing producer must never silence the others.
            _logger.LogError(ex, "Producing {CardType} hints failed", producer.CardType);
            return null;
        }
    }

    private async Task<int> DeliverAsync(IReadOnlyList<ProactiveCandidate> candidates, int budget, DateTime nowUtc, CancellationToken cancellationToken)
    {
        var delivered = 0;
        foreach (var candidate in candidates)
        {
            if (delivered >= budget)
            {
                break;
            }

            var key = candidate.Card.SourceKey;
            if (string.IsNullOrWhiteSpace(key)
                || (!candidate.RenewsExisting && await _cards.FindBySourceKeyAsync(key).ConfigureAwait(false) is not null))
            {
                continue;
            }

            var card = candidate.RenewsExisting
                ? await _cards.RenewAsync(candidate.Card, cancellationToken).ConfigureAwait(false)
                : await _cards.PublishAsync(candidate.Card, cancellationToken).ConfigureAwait(false);
            await _deliveries.AddAsync(new ProactiveDelivery
            {
                Id = Guid.NewGuid(),
                CardId = card.Id,
                CardType = card.CardType,
                SourceKey = candidate.LedgerKey ?? key,
                SubjectId = candidate.SubjectId,
                DeliveredAtUtc = nowUtc
            }).ConfigureAwait(false);
            delivered++;
        }

        return delivered;
    }

    private static DateTime Min(DateTime first, DateTime second) => first <= second ? first : second;
}
