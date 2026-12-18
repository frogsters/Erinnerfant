using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.Contacts;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Erinnerfant.Tests;

public sealed class Issue96ContactSortingTests
{
    [Fact]
    public void AutomaticOrder_SortsByHeartThenStarThenLastCallThenName()
    {
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);
        var heart = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Zoe", Importance = ContactImportance.Heart, IsActive = true };
        var star = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Berta", Importance = ContactImportance.Star, IsActive = true };
        var recent = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Otto", Importance = ContactImportance.Unmarked, LastCalledAtUtc = now, IsActive = true };
        var alpha = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Anton", Importance = ContactImportance.Unmarked, IsActive = true };

        var all = new[] { alpha, recent, star, heart };
        var favs = all.Select(c => c.Id).ToHashSet();

        var ordered = StartPageContacts.SelectFavorites(all, favs, manualOrder: null).Select(c => c.DisplayName).ToList();
        Assert.Equal(["Zoe", "Berta", "Otto", "Anton"], ordered);
    }

    [Fact]
    public void ManualOrder_OverridesAutomaticAndAppendsNewFavoritesAutomatically()
    {
        var a = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Anton", Importance = ContactImportance.Unmarked, IsActive = true };
        var b = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Berta", Importance = ContactImportance.Star, IsActive = true };
        var c = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Clara", Importance = ContactImportance.Heart, IsActive = true };
        var d = new SocialContact { Id = Guid.NewGuid(), DisplayName = "Dora", Importance = ContactImportance.Unmarked, IsActive = true };

        var all = new[] { a, b, c, d };
        var favs = all.Select(x => x.Id).ToHashSet();
        // Caregiver manually placed Anton before Dora, plus an unknown/deleted id; Clara (Heart) and Berta (Star) are new.
        var manual = new[] { a.Id, Guid.NewGuid(), d.Id };

        var ordered = StartPageContacts.SelectFavorites(all, favs, manual).Select(x => x.DisplayName).ToList();
        Assert.Equal(["Anton", "Dora", "Clara", "Berta"], ordered);
    }

    [Fact]
    public void MoveInOrder_MovesUpAndDownAndClampsAtEnds()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var id3 = Guid.NewGuid();

        var up = StartPageContacts.MoveInOrder([id1, id2, id3], id2, -1);
        Assert.Equal([id2, id1, id3], up);

        var clampedTop = StartPageContacts.MoveInOrder(up, id2, -1);
        Assert.Equal([id2, id1, id3], clampedTop);

        var down = StartPageContacts.MoveInOrder(up, id1, +1);
        Assert.Equal([id2, id3, id1], down);

        var clampedBottom = StartPageContacts.MoveInOrder(down, id1, +1);
        Assert.Equal([id2, id3, id1], clampedBottom);
    }

    [Fact]
    public async Task FavoritesConfigJson_RoundTripsManualOrderAndResetToAutomatic()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"erinnerfant-96-{Guid.NewGuid():N}.db3");
        try
        {
            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(dbPath),
                NullLogger<SqliteConnectionProvider>.Instance);
            var repo = new HomeWidgetLayoutRepository(provider);

            var id1 = Guid.NewGuid();
            var id2 = Guid.NewGuid();
            var instance = new HomeWidgetInstance
            {
                TypeKey = HomeWidgetTypes.ContactsFavorites,
                Position = 0,
                Size = HomeWidgetSize.Wide,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new FavoritesWidgetConfig
                {
                    ManualOrder = true,
                    OrderedContactIds = [id2, id1],
                    ShowPhoneTile = true
                })
            };
            await repo.SaveAsync(instance);

            var loaded = await repo.GetFirstByTypeAsync(HomeWidgetTypes.ContactsFavorites);
            Assert.NotNull(loaded);
            var cfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(loaded!.ConfigJson);
            Assert.True(cfg.ManualOrder);
            Assert.Equal([id2, id1], cfg.OrderedContactIds);

            // Reset to automatic
            loaded.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg with { ManualOrder = false, OrderedContactIds = [] });
            await repo.SaveAsync(loaded);

            var reset = await repo.GetFirstByTypeAsync(HomeWidgetTypes.ContactsFavorites);
            var resetCfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(reset!.ConfigJson);
            Assert.False(resetCfg.ManualOrder);
            Assert.Empty(resetCfg.OrderedContactIds);
        }
        finally
        {
            if (File.Exists(dbPath))
            {
                File.Delete(dbPath);
            }
        }
    }
}
