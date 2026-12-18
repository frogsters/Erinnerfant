using Erinnerfant.Data;
using Erinnerfant.Models.Knowledge;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace Erinnerfant.Tests;

public sealed class KnowledgeRepositoryTests
{
    [Fact]
    public async Task Upsert_InsertsAndUpdatesBySourceAndEntityId()
    {
        await using var db = new TestDatabase();
        var repo = new KnowledgeRepository(db.Provider);
        var entityId = Guid.NewGuid();
        var t1 = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var t2 = t1.AddHours(2);

        await repo.UpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Diary,
            SourceEntityId = entityId,
            Type = KnowledgeEntryType.Event,
            Content = "Spaziergang im Park",
            OccurredAtUtc = t1,
            CreatedAtUtc = t1,
            UpdatedAtUtc = t1,
            ExpiresAtUtc = t1.AddMonths(12),
            ContextJson = new KnowledgeContext { PersonName = "Anna", Mood = "happy" }.ToJson()
        });

        var first = await repo.GetBySourceAsync(KnowledgeSourceKind.Diary, entityId);
        Assert.NotNull(first);
        Assert.Equal("Spaziergang im Park", first.Content);

        await repo.UpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Diary,
            SourceEntityId = entityId,
            Type = KnowledgeEntryType.Event,
            Content = "Langer Spaziergang im Stadtpark",
            OccurredAtUtc = t1,
            CreatedAtUtc = t2,
            UpdatedAtUtc = t2,
            ExpiresAtUtc = t1.AddMonths(12),
            ContextJson = new KnowledgeContext { PersonName = "Anna", PlaceName = "Stadtpark" }.ToJson()
        });

        var all = await repo.QueryAsync();
        Assert.Single(all);
        Assert.Equal(first.Id, all[0].Id);
        Assert.Equal(t1, all[0].CreatedAtUtc);
        Assert.Equal(t2, all[0].UpdatedAtUtc);
        Assert.Equal("Langer Spaziergang im Stadtpark", all[0].Content);
        var ctx = KnowledgeContext.FromJson(all[0].ContextJson);
        Assert.Equal("Stadtpark", ctx.PlaceName);
    }

    [Fact]
    public async Task QueryAndDeleteExpired_FilterAndPurgeCorrectly()
    {
        await using var db = new TestDatabase();
        var repo = new KnowledgeRepository(db.Provider);
        var now = new DateTime(2026, 12, 18, 12, 0, 0, DateTimeKind.Utc);

        await repo.UpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Diary,
            SourceEntityId = Guid.NewGuid(),
            Type = KnowledgeEntryType.Event,
            Content = "Alt",
            OccurredAtUtc = now.AddMonths(-13),
            CreatedAtUtc = now.AddMonths(-13),
            UpdatedAtUtc = now.AddMonths(-13),
            ExpiresAtUtc = now.AddMonths(-1)
        });
        await repo.UpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.People,
            SourceEntityId = Guid.NewGuid(),
            Type = KnowledgeEntryType.Person,
            Content = "Anna (Tochter)",
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            ExpiresAtUtc = null
        });

        var active = await repo.QueryAsync(new KnowledgeQuery(ActiveAtUtc: now));
        Assert.Single(active);
        Assert.Equal(KnowledgeSourceKind.People, active[0].Source);

        var deleted = await repo.DeleteExpiredAsync(now);
        Assert.Equal(1, deleted);

        var remaining = await repo.QueryAsync();
        Assert.Single(remaining);
        Assert.Equal("Anna (Tochter)", remaining[0].Content);
    }

    [Fact]
    public async Task SqliteConnectionProvider_AddsKnowledgeTableToExistingDatabase()
    {
        var path = Path.Combine(Path.GetTempPath(), $"erinnerfant-knowledge-upgrade-{Guid.NewGuid():N}.db3");
        try
        {
            var legacy = new SQLiteAsyncConnection(path);
            await legacy.ExecuteAsync("CREATE TABLE LegacyMarker (Id INTEGER PRIMARY KEY)");
            await legacy.CloseAsync();

            await using var provider = new SqliteConnectionProvider(
                new DatabaseOptions(path),
                NullLogger<SqliteConnectionProvider>.Instance);
            var repo = new KnowledgeRepository(provider);
            var id = Guid.NewGuid();
            await repo.UpsertAsync(new KnowledgeEntry
            {
                Source = KnowledgeSourceKind.Profile,
                SourceEntityId = id,
                Type = KnowledgeEntryType.ProfileFact,
                Content = "Lieblingsblume: Rose",
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            });

            var loaded = await repo.GetBySourceAsync(KnowledgeSourceKind.Profile, id);
            Assert.NotNull(loaded);
            Assert.Equal("Lieblingsblume: Rose", loaded.Content);
        }
        finally
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
