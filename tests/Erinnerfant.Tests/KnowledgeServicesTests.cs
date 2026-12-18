using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Galleries;
using Erinnerfant.Models.Knowledge;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Knowledge;
using Erinnerfant.Services.Quiz;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class KnowledgeServicesTests
{
    private sealed class FakeTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public DateTimeOffset Current { get; set; } = utcNow;
        public override DateTimeOffset GetUtcNow() => Current;
    }

    private sealed class InMemoryKnowledgeStateStore : IKnowledgeStateStore
    {
        public DateTime? LastCleanupUtc { get; set; }
        public bool IsBackfillCompleted { get; set; }
    }

    private sealed class StubCatalogService : IQuestionCatalogService
    {
        public Task<IReadOnlyList<CatalogQuestion>> GetQuestionsAsync(
            QuestionTopic? topic = null,
            QuestionDifficulty? difficulty = null,
            QuestionSource? source = null,
            CancellationToken cancellationToken = default)
        {
            IReadOnlyList<CatalogQuestion> list =
            [
                new CatalogQuestion("T-1", QuestionTopic.EverydayLife, QuestionDifficulty.Easy, "Welche Farbe hat Schnee?", "Weiß", ["Rot", "Grün", "Blau"], QuestionSource.Curated, "CC0", "test")
            ];
            return Task.FromResult(list);
        }

        public Task<CatalogQuestion?> FindAsync(string id, CancellationToken cancellationToken = default) =>
            Task.FromResult<CatalogQuestion?>(null);

        public Task<QuestionCatalog> GetCatalogAsync(CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();
    }

    [Fact]
    public async Task Writer_Sets12MonthExpiryForDiaryAndCalls_AndNoExpiryForPeopleAndGalleries()
    {
        await using var db = new TestDatabase();
        var repo = new KnowledgeRepository(db.Provider);
        var now = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
        var writer = new KnowledgeWriter(repo, new FakeTimeProvider(now), new FakeSettingsService(), NullLogger<KnowledgeWriter>.Instance);

        var evt = new Event { Id = Guid.NewGuid(), Date = now.UtcDateTime.Date, LoggedAtUtc = now.UtcDateTime, Title = "Kaffee mit Anna" };
        await writer.WriteEventAsync(evt, "Anna");

        var call = new CallRecord { Id = Guid.NewGuid(), ContactName = "Peter", TimestampUtc = now.UtcDateTime };
        await writer.WriteCallAsync(call);

        var person = new Person { Id = Guid.NewGuid(), Name = "Anna", Relationship = "Tochter" };
        await writer.WritePersonAsync(person);

        var gallery = new PhotoGallery { Id = Guid.NewGuid(), Title = "Familie", IsEnabledForGames = true };
        var photo = new GalleryPhoto { Id = Guid.NewGuid(), GalleryId = gallery.Id, Caption = "Sommer 1995", AddedAtUtc = now.UtcDateTime };
        await writer.WriteGalleryPhotoAsync(gallery, photo, ["Anna"], ["Wien"]);

        var diaryEntry = await repo.GetBySourceAsync(KnowledgeSourceKind.Diary, evt.Id);
        var callEntry = await repo.GetBySourceAsync(KnowledgeSourceKind.Calls, call.Id);
        var personEntry = await repo.GetBySourceAsync(KnowledgeSourceKind.People, person.Id);
        var photoEntry = await repo.GetBySourceAsync(KnowledgeSourceKind.Galleries, photo.Id);

        Assert.NotNull(diaryEntry);
        Assert.Equal(now.UtcDateTime.AddMonths(12), diaryEntry.ExpiresAtUtc);
        Assert.NotNull(callEntry);
        Assert.Equal(now.UtcDateTime.AddMonths(12), callEntry.ExpiresAtUtc);
        Assert.NotNull(personEntry);
        Assert.Null(personEntry.ExpiresAtUtc);
        Assert.NotNull(photoEntry);
        Assert.Null(photoEntry.ExpiresAtUtc);
        var photoCtx = KnowledgeContext.FromJson(photoEntry.ContextJson);
        Assert.Contains("Anna", photoCtx.PersonNames!);
        Assert.Contains("Wien", photoCtx.PlaceNames!);

        // Disabling game flag removes the gallery photo entry.
        gallery.IsEnabledForGames = false;
        await writer.WriteGalleryPhotoAsync(gallery, photo);
        Assert.Null(await repo.GetBySourceAsync(KnowledgeSourceKind.Galleries, photo.Id));

        // Excluding an event removes the diary entry.
        evt.IsExcludedFromScoring = true;
        await writer.WriteEventAsync(evt);
        Assert.Null(await repo.GetBySourceAsync(KnowledgeSourceKind.Diary, evt.Id));
    }

    [Fact]
    public async Task CleanupService_RespectsDailyGuardAndDeletesExpiredEntries()
    {
        await using var db = new TestDatabase();
        var repo = new KnowledgeRepository(db.Provider);
        var clock = new FakeTimeProvider(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero));
        var state = new InMemoryKnowledgeStateStore();
        var cleanup = new KnowledgeCleanupService(repo, state, clock, NullLogger<KnowledgeCleanupService>.Instance);

        await repo.UpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Diary,
            SourceEntityId = Guid.NewGuid(),
            Type = KnowledgeEntryType.Event,
            Content = "Abgelaufen",
            CreatedAtUtc = clock.Current.UtcDateTime.AddMonths(-13),
            UpdatedAtUtc = clock.Current.UtcDateTime.AddMonths(-13),
            ExpiresAtUtc = clock.Current.UtcDateTime.AddDays(-1)
        });

        var firstRun = await cleanup.RunIfDueAsync();
        Assert.Equal(1, firstRun);
        Assert.Equal(clock.Current.UtcDateTime, state.LastCleanupUtc);

        // Add another expired entry within 24 hours: daily guard skips it.
        await repo.UpsertAsync(new KnowledgeEntry
        {
            Source = KnowledgeSourceKind.Calls,
            SourceEntityId = Guid.NewGuid(),
            Type = KnowledgeEntryType.Call,
            Content = "Noch abgelaufen",
            CreatedAtUtc = clock.Current.UtcDateTime.AddMonths(-13),
            UpdatedAtUtc = clock.Current.UtcDateTime.AddMonths(-13),
            ExpiresAtUtc = clock.Current.UtcDateTime.AddHours(-1)
        });
        clock.Current = clock.Current.AddHours(5);
        Assert.Equal(0, await cleanup.RunIfDueAsync());

        // After 24 hours it runs again.
        clock.Current = clock.Current.AddHours(20);
        Assert.Equal(1, await cleanup.RunIfDueAsync());
    }

    [Fact]
    public async Task KnowledgeQuestionSource_BuildsPersonAndProfilePrompts_AndFillsFromCatalog()
    {
        await using var db = new TestDatabase();
        var repo = new KnowledgeRepository(db.Provider);
        var now = new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);
        var clock = new FakeTimeProvider(now);
        var writer = new KnowledgeWriter(repo, clock, new FakeSettingsService(), NullLogger<KnowledgeWriter>.Instance);

        await writer.WritePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Anna", Relationship = "Tochter" });
        await writer.WritePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Peter", Relationship = "Sohn" });

        var source = new KnowledgeQuestionSource(repo, new StubCatalogService(), clock, NullLogger<KnowledgeQuestionSource>.Instance);
        var prompts = await source.GetPromptsAsync(new QuizQuestionRequest(new DateOnly(2026, 12, 18), Count: 3));

        Assert.Equal(3, prompts.Count);
        Assert.Contains(prompts, p => p.Id.StartsWith("knowledge:", StringComparison.Ordinal) && p.Text.Contains("Anna", StringComparison.Ordinal));
        Assert.Contains(prompts, p => p.Id == "T-1");
    }
}
