using Erinnerfant.Models;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Recall;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class ListServiceTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 9, 15, 0, TimeSpan.Zero);

    private readonly TestDatabase _db = new();
    private readonly FixedTimeProvider _time = new(Now);
    private readonly FeatureFlagService _features;
    private readonly ListService _service;

    public ListServiceTests()
    {
        var recall = new RecallService(_db.Database, new RecallScheduler(), _time, NullLogger<RecallService>.Instance);
        _features = new FeatureFlagService(_db.Features, new LocalPackageEntitlementProvider(), NullLogger<FeatureFlagService>.Instance);
        _service = new ListService(_db.Lists, _db.Database, _db.People, recall, _features, _time, NullLogger<ListService>.Instance);
    }

    public Task InitializeAsync() => _features.InitializeAsync();

    public async Task DisposeAsync()
    {
        _features.Dispose();
        await _db.DisposeAsync();
    }

    [Fact]
    public async Task CreateListAsync_PersistsActiveListWithTrimmedTitleAndUtcTimestamp()
    {
        var list = await _service.CreateListAsync("  Einkauf Samstag ", ListType.Shopping);

        var stored = await _db.Lists.GetListAsync(list.Id);
        Assert.NotNull(stored);
        Assert.NotEqual(Guid.Empty, stored!.Id);
        Assert.Equal("Einkauf Samstag", stored.Title);
        Assert.Equal(ListType.Shopping, stored.Type);
        Assert.Equal(Now.UtcDateTime, stored.CreatedAt);
        Assert.True(stored.IsActive);
    }

    [Fact]
    public async Task CreateListAsync_WithoutSetup_UsesEmptyPersonId()
    {
        var list = await _service.CreateListAsync("Packen", ListType.Packing);

        Assert.Equal(Guid.Empty, list.CreatedByPersonId);
    }

    [Fact]
    public async Task CreateListAsync_AfterSetup_UsesPrimaryPerson()
    {
        var person = await AddPrimaryPersonAsync();

        var list = await _service.CreateListAsync("Packen", ListType.Packing);

        Assert.Equal(person.Id, list.CreatedByPersonId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task CreateListAsync_EmptyTitle_Throws(string title)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _service.CreateListAsync(title, ListType.Other));
        Assert.Empty(await _db.Lists.GetListsAsync(isActive: true));
    }

    [Fact]
    public async Task AddItemAsync_AppendsTrimmedItemsInOrder()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);

        var first = await _service.AddItemAsync(list.Id, " Milch ");
        var second = await _service.AddItemAsync(list.Id, "Brot");

        Assert.Equal("Milch", first.Text);
        Assert.Equal(0, first.SortOrder);
        Assert.Equal(1, second.SortOrder);
        Assert.False(first.IsChecked);

        var details = await _service.GetListAsync(list.Id);
        Assert.Equal(new[] { "Milch", "Brot" }, details!.Items.Select(i => i.Text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task AddItemAsync_EmptyText_Throws(string text)
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);

        await Assert.ThrowsAsync<ArgumentException>(() => _service.AddItemAsync(list.Id, text));
    }

    [Fact]
    public async Task AddItemAsync_UnknownList_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.AddItemAsync(Guid.NewGuid(), "Milch"));
    }

    [Fact]
    public async Task AddItemAsync_FinishedList_Throws()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.ArchiveListAsync(list.Id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _service.AddItemAsync(list.Id, "Milch"));
    }

    [Fact]
    public async Task SetItemCheckedAsync_Check_SetsCheckedAtAndKeepsItemInList()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");
        await _service.AddItemAsync(list.Id, "Brot");

        var updated = await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        Assert.True(updated.IsChecked);
        Assert.Equal(Now.UtcDateTime, updated.CheckedAt);
        var details = await _service.GetListAsync(list.Id);
        Assert.Equal(2, details!.Items.Count);
        Assert.True(details.Items[0].IsChecked);
        Assert.Equal(Now.UtcDateTime, details.Items[0].CheckedAt);
    }

    [Fact]
    public async Task SetItemCheckedAsync_Uncheck_ClearsCheckedAt()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");
        await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        var updated = await _service.SetItemCheckedAsync(item.Id, isChecked: false);

        Assert.False(updated.IsChecked);
        Assert.Null(updated.CheckedAt);
        var stored = await _db.Lists.GetItemAsync(item.Id);
        Assert.False(stored!.IsChecked);
        Assert.Null(stored.CheckedAt);
    }

    [Fact]
    public async Task SetItemCheckedAsync_SameStateAgain_KeepsOriginalCheckedAt()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");
        await _service.SetItemCheckedAsync(item.Id, isChecked: true);
        _time.Now = Now.AddHours(2);

        var updated = await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        Assert.Equal(Now.UtcDateTime, updated.CheckedAt);
    }

    [Fact]
    public async Task SetItemCheckedAsync_Check_CreatesListEventWithRecallTask()
    {
        var person = await AddPrimaryPersonAsync();
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");

        await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        var evt = await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, item.Id);
        Assert.NotNull(evt);
        Assert.Equal(EventSource.List, evt!.Source);
        Assert.Equal("Einkauf: Milch erledigt", evt.Title);
        Assert.Equal(Now.Date, evt.Date);
        Assert.Equal(Now.UtcDateTime, evt.LoggedAtUtc);
        Assert.Equal(person.Id, evt.CreatedByPersonId);

        var dueTomorrow = await _db.Database.GetDueRecallTasksAsync(Now.Date.AddDays(1));
        Assert.Equal(evt.Id, Assert.Single(dueTomorrow).EventId);
    }

    [Fact]
    public async Task SetItemCheckedAsync_WithListRecallEventsDisabled_ChecksWithoutCreatingAnEvent()
    {
        await _features.SetFeatureEnabledAsync(FeatureNames.ListRecallEvents, false);
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");

        var updated = await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        Assert.True(updated.IsChecked);
        Assert.Null(await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, item.Id));
        Assert.Empty(await _db.Database.GetDueRecallTasksAsync(Now.Date.AddDays(30)));
    }

    [Fact]
    public async Task SetItemCheckedAsync_Uncheck_RemovesListEventAndItsRecallTasks()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");
        await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        await _service.SetItemCheckedAsync(item.Id, isChecked: false);

        Assert.Null(await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, item.Id));
        Assert.Empty(await _db.Database.GetDueRecallTasksAsync(Now.Date.AddDays(30)));
    }

    [Fact]
    public async Task SetItemCheckedAsync_CheckUncheckCheck_LeavesExactlyOneEvent()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");

        await _service.SetItemCheckedAsync(item.Id, isChecked: true);
        await _service.SetItemCheckedAsync(item.Id, isChecked: false);
        await _service.SetItemCheckedAsync(item.Id, isChecked: true);
        await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        Assert.Single(await _db.Database.GetEventsForDateAsync(Now.Date));
        Assert.Single(await _db.Database.GetDueRecallTasksAsync(Now.Date.AddDays(1)));
    }

    [Fact]
    public async Task ArchiveListAsync_KeepsEventsOfCheckedItems()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        var item = await _service.AddItemAsync(list.Id, "Milch");
        await _service.SetItemCheckedAsync(item.Id, isChecked: true);

        await _service.ArchiveListAsync(list.Id);

        Assert.NotNull(await _db.Database.GetEventBySourceReferenceAsync(EventSource.List, item.Id));
    }

    [Fact]
    public async Task SetItemCheckedAsync_UnknownItem_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.SetItemCheckedAsync(Guid.NewGuid(), true));
    }

    [Fact]
    public async Task GetActiveListsAsync_ReportsProgress()
    {
        var shopping = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        _time.Now = Now.AddMinutes(1);
        var empty = await _service.CreateListAsync("Leer", ListType.Other);
        var milk = await _service.AddItemAsync(shopping.Id, "Milch");
        await _service.AddItemAsync(shopping.Id, "Brot");
        await _service.SetItemCheckedAsync(milk.Id, isChecked: true);

        var summaries = await _service.GetActiveListsAsync();

        Assert.Equal(new[] { empty.Id, shopping.Id }, summaries.Select(s => s.List.Id));
        Assert.Equal(ListItemCounts.Empty, summaries[0].Counts);
        Assert.Equal(new ListItemCounts(2, 1), summaries[1].Counts);
    }

    [Fact]
    public async Task ArchiveListAsync_HidesListWithoutDeletingIt()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.AddItemAsync(list.Id, "Milch");

        await _service.ArchiveListAsync(list.Id);

        Assert.Empty(await _service.GetActiveListsAsync());
        var details = await _service.GetListAsync(list.Id);
        Assert.NotNull(details);
        Assert.False(details!.List.IsActive);
        Assert.Single(details.Items);
        Assert.Single(await _db.Lists.GetListsAsync(isActive: false));
    }

    [Fact]
    public async Task ArchiveListAsync_UnknownList_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.ArchiveListAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetListAsync_UnknownList_ReturnsNull()
    {
        Assert.Null(await _service.GetListAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetItemSuggestionsAsync_SuggestsEntriesOfFinishedListsAndPrefersSameType()
    {
        var oldShopping = await _service.CreateListAsync("Alter Einkauf", ListType.Shopping);
        await _service.AddItemAsync(oldShopping.Id, "Milchreis");
        await _service.ArchiveListAsync(oldShopping.Id);
        var packing = await _service.CreateListAsync("Reise", ListType.Packing);
        await _service.AddItemAsync(packing.Id, "Milchpulver");
        await _service.AddItemAsync(packing.Id, "Milchpulver");
        var current = await _service.CreateListAsync("Einkauf", ListType.Shopping);

        var suggestions = await _service.GetItemSuggestionsAsync(current.Id, "milch");

        Assert.Equal(new[] { "Milchreis", "Milchpulver" }, suggestions);
    }

    [Fact]
    public async Task GetItemSuggestionsAsync_SkipsOpenEntriesOfTheListButKeepsCheckedOnes()
    {
        var old = await _service.CreateListAsync("Alt", ListType.Shopping);
        await _service.AddItemAsync(old.Id, "Butter");
        await _service.AddItemAsync(old.Id, "Buttermilch");
        var current = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.AddItemAsync(current.Id, "butter");
        var done = await _service.AddItemAsync(current.Id, "Buttermilch");
        await _service.SetItemCheckedAsync(done.Id, true);

        var suggestions = await _service.GetItemSuggestionsAsync(current.Id, "but");

        Assert.Equal(new[] { "Buttermilch" }, suggestions);
    }

    [Fact]
    public async Task GetItemSuggestionsAsync_ReturnsAtMostFiveByDefault()
    {
        var old = await _service.CreateListAsync("Alt", ListType.Shopping);
        foreach (var text in new[] { "Apfel", "Apfelsaft", "Apfelmus", "Apfelstrudel", "Aprikosen", "Apfelessig", "Ananas" })
        {
            await _service.AddItemAsync(old.Id, text);
        }

        var current = await _service.CreateListAsync("Einkauf", ListType.Shopping);

        var suggestions = await _service.GetItemSuggestionsAsync(current.Id, "ap");

        Assert.Equal(5, suggestions.Count);
        Assert.DoesNotContain("Ananas", suggestions);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task GetItemSuggestionsAsync_EmptyQuery_ReturnsNothing(string? query)
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        await _service.AddItemAsync(list.Id, "Milch");
        await _service.ArchiveListAsync(list.Id);
        var current = await _service.CreateListAsync("Neu", ListType.Shopping);

        Assert.Empty(await _service.GetItemSuggestionsAsync(current.Id, query));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task GetItemSuggestionsAsync_MaxResultsOutOfRange_Throws(int maxResults)
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.GetItemSuggestionsAsync(list.Id, "m", maxResults));
    }

    [Fact]
    public async Task GetItemSuggestionsAsync_UnknownList_Throws()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _service.GetItemSuggestionsAsync(Guid.NewGuid(), "m"));
    }

    [Fact]
    public async Task GetItemSuggestionsAsync_Cancelled_Throws()
    {
        var list = await _service.CreateListAsync("Einkauf", ListType.Shopping);
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _service.GetItemSuggestionsAsync(list.Id, "m", cancellationToken: cts.Token));
    }

    private async Task<Person> AddPrimaryPersonAsync()
    {
        var person = new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true };
        await _db.People.SavePersonAsync(person);
        return person;
    }
}
