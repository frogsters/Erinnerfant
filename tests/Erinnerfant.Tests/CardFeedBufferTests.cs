using Erinnerfant.Models;
using Erinnerfant.Services.Cards;

namespace Erinnerfant.Tests;

/// <summary>Guards the scroll buffering of the card feed of issue #24.</summary>
public sealed class CardFeedBufferTests : IDisposable
{
    private static readonly TimeSpan Quiet = CardFeedBuffer.DefaultQuietDelay;

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero));
    private readonly CardFeedBuffer _buffer;
    private readonly List<IReadOnlyList<ProactiveCard>> _flushed = new();
    private readonly List<bool> _scrolling = new();

    public CardFeedBufferTests()
    {
        _buffer = new CardFeedBuffer(_time);
        _buffer.Flushed += (_, cards) => _flushed.Add(cards);
        _buffer.ScrollingChanged += (_, isScrolling) => _scrolling.Add(isScrolling);
    }

    public void Dispose() => _buffer.Dispose();

    [Fact]
    public void QuietDelay_IsAFewSecondsAtMost()
    {
        Assert.InRange(Quiet, TimeSpan.FromMilliseconds(500), TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void WithoutScrolling_CardsAreShownRightAway()
    {
        var cards = Cards("Anna");

        _buffer.Submit(cards);

        Assert.Same(cards, Assert.Single(_flushed));
        Assert.False(_buffer.HasPending);
    }

    [Fact]
    public void WhileScrolling_CardsAreHeldBackUntilScrollingRests()
    {
        _buffer.NotifyScrolled();
        var cards = Cards("Anna", "Ben");

        _buffer.Submit(cards);

        Assert.Empty(_flushed);
        Assert.True(_buffer.HasPending);
        _time.Advance(Quiet - TimeSpan.FromMilliseconds(1));
        Assert.Empty(_flushed);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Same(cards, Assert.Single(_flushed));
        Assert.False(_buffer.IsScrolling);
        Assert.False(_buffer.HasPending);
    }

    [Fact]
    public void ContinuedScrolling_KeepsHoldingBack()
    {
        _buffer.NotifyScrolled();
        _buffer.Submit(Cards("Anna"));

        for (var i = 0; i < 5; i++)
        {
            _time.Advance(Quiet - TimeSpan.FromMilliseconds(100));
            _buffer.NotifyScrolled();
        }

        Assert.Empty(_flushed);
        Assert.True(_buffer.IsScrolling);
    }

    [Fact]
    public void SeveralUpdatesWhileScrolling_AreShownTogetherAsTheLatestList()
    {
        _buffer.NotifyScrolled();
        _buffer.Submit(Cards("Anna"));
        _buffer.Submit(Cards("Anna", "Ben"));
        var latest = Cards("Anna", "Ben", "Carla");
        _buffer.Submit(latest);

        _time.Advance(Quiet);

        Assert.Same(latest, Assert.Single(_flushed));
    }

    [Fact]
    public void ScrollingWithoutNewCards_FlushesNothing()
    {
        _buffer.NotifyScrolled();
        _time.Advance(Quiet);

        Assert.Empty(_flushed);
        Assert.Equal(new[] { true, false }, _scrolling);
    }

    [Fact]
    public void ScrollingChanged_IsReportedOncePerScrollGestureAfterTheFlush()
    {
        _buffer.NotifyScrolled();
        _buffer.NotifyScrolled();
        _buffer.Submit(Cards("Anna"));
        var order = new List<string>();
        _buffer.Flushed += (_, _) => order.Add("flush");
        _buffer.ScrollingChanged += (_, isScrolling) => order.Add(isScrolling ? "start" : "stop");

        _time.Advance(Quiet);

        Assert.Equal(new[] { true, false }, _scrolling);
        Assert.Equal(new[] { "flush", "stop" }, order);
    }

    [Fact]
    public void Dispose_DropsHeldBackCards()
    {
        _buffer.NotifyScrolled();
        _buffer.Submit(Cards("Anna"));

        _buffer.Dispose();
        _time.Advance(Quiet);

        Assert.Empty(_flushed);
    }

    [Fact]
    public void Dispatcher_RunsTheFlush()
    {
        var dispatched = 0;
        using var buffer = new CardFeedBuffer(_time, action => { dispatched++; action(); });
        buffer.NotifyScrolled();

        _time.Advance(Quiet);

        Assert.Equal(1, dispatched);
    }

    private static IReadOnlyList<ProactiveCard> Cards(params string[] titles) =>
        titles.Select(t => new ProactiveCard { Id = Guid.NewGuid(), Title = t }).ToList();
}
