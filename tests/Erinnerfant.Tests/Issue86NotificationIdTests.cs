using Erinnerfant.Models;
using Erinnerfant.Services.Cards;

namespace Erinnerfant.Tests;

/// <summary>The notification id of a card (issue #86): derived from its source key, so renewing replaces the notification.</summary>
public sealed class Issue86NotificationIdTests
{
    [Fact]
    public void ACardWithAKey_GetsTheSameIdWhateverItsCardId()
    {
        var first = new ProactiveCard { Id = Guid.NewGuid(), SourceKey = "check-in:openlist:1:2026-12-13" };
        var renewed = new ProactiveCard { Id = Guid.NewGuid(), SourceKey = "check-in:openlist:1:2026-12-13" };

        Assert.Equal(CardNotificationIds.For(first), CardNotificationIds.For(renewed));
    }

    [Fact]
    public void DifferentKeys_GetDifferentIds()
    {
        var anna = new ProactiveCard { SourceKey = "contact:anna" };
        var ben = new ProactiveCard { SourceKey = "contact:ben" };

        Assert.NotEqual(CardNotificationIds.For(anna), CardNotificationIds.For(ben));
    }

    [Fact]
    public void TheKeyHash_IsTheSameInEveryProcess()
    {
        // FNV-1a of "a"; a randomized string hash code would differ between processes.
        Assert.Equal(unchecked((int)0xE40C292C), CardNotificationIds.For(new ProactiveCard { SourceKey = "a" }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ACardWithoutAKey_FallsBackToItsCardId(string? key)
    {
        var card = new ProactiveCard { Id = Guid.NewGuid(), SourceKey = key };

        Assert.Equal(BitConverter.ToInt32(card.Id.ToByteArray(), 0), CardNotificationIds.For(card));
        Assert.Single(CardNotificationIds.AllFor(card));
    }

    [Fact]
    public void AllIds_IncludeTheOneEarlierVersionsUsed()
    {
        var card = new ProactiveCard { Id = Guid.NewGuid(), SourceKey = "check-in:Morning:2026-12-13" };

        var ids = CardNotificationIds.AllFor(card);

        Assert.Equal(CardNotificationIds.For(card), ids[0]);
        Assert.Contains(BitConverter.ToInt32(card.Id.ToByteArray(), 0), ids);
    }

    [Fact]
    public async Task RetiringACard_WithdrawsItsNotificationByTheCard()
    {
        await using var db = new TestDatabase();
        var alerts = new FakeCardAlertCoordinator();
        var cards = new CardService(db.Cards, alerts, TimeProvider.System, Microsoft.Extensions.Logging.Abstractions.NullLogger<CardService>.Instance);
        var card = await cards.PublishAsync(new ProactiveCard { SourceKey = "k", CardType = ProactiveCardType.CheckIn, Title = "T", ShortText = "S" });

        await cards.RetireAsync(ProactiveCardType.CheckIn, []);

        Assert.Equal(card.Id, Assert.Single(alerts.Withdrawn));
    }
}
