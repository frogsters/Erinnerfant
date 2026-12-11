using Erinnerfant.Models;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// One producer of proactive cards in the priority pipeline of the periodic worker (issue #22), e.g. contact reminders.
/// Producers only build card data; the worker applies budget, quiet hours and cooldowns and publishes through the card
/// system (#24).
/// </summary>
public interface IProactiveCardProducer
{
    /// <summary>Gets the category of the produced cards; a dismissed card silences the category for the rest of the day.</summary>
    ProactiveCardType CardType { get; }

    /// <summary>Gets the producer's place in the pipeline.</summary>
    ProactiveProducerPriority Priority { get; }

    /// <summary>Builds the cards due now.</summary>
    /// <param name="context">The run of the worker.</param>
    /// <param name="cancellationToken">Cancels the run.</param>
    Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default);
}
