using Erinnerfant.Models;
using Erinnerfant.Services.Proactive;

namespace Erinnerfant.Tests;

/// <summary>An <see cref="IRandomProvider"/> returning the given numbers in turn, then repeating the last one.</summary>
internal sealed class FixedRandomProvider : IRandomProvider
{
    private readonly Queue<double> _values;
    private double _last;

    public FixedRandomProvider(params double[] values)
    {
        _values = new Queue<double>(values);
        _last = values.Length > 0 ? values[^1] : 0.5;
    }

    public double NextDouble() => _values.TryDequeue(out var value) ? value : _last;
}

/// <summary>A producer whose candidates and failures the tests set.</summary>
internal sealed class FakeProactiveProducer : IProactiveCardProducer
{
    public FakeProactiveProducer(ProactiveCardType cardType, ProactiveProducerPriority priority)
    {
        CardType = cardType;
        Priority = priority;
    }

    public ProactiveCardType CardType { get; }

    public ProactiveProducerPriority Priority { get; }

    public List<string> DueKeys { get; } = new();

    public Exception? Failure { get; set; }

    public List<ProactiveContext> Contexts { get; } = new();

    public void Due(params string[] keys) => DueKeys.AddRange(keys);

    public Task<ProactiveProduction> ProduceAsync(ProactiveContext context, CancellationToken cancellationToken = default)
    {
        Contexts.Add(context);
        if (Failure is not null)
        {
            return Task.FromException<ProactiveProduction>(Failure);
        }

        var candidates = DueKeys
            .Select(key => new ProactiveCandidate(new ProactiveCard { SourceKey = key, CardType = CardType, Title = key, ShortText = key }, SubjectId: null))
            .ToList();
        return Task.FromResult(new ProactiveProduction(candidates, DueKeys.ToList()));
    }
}
