using Erinnerfant.Models;

namespace Erinnerfant.Tests;

public sealed class ListRepositoryTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task SaveListAsync_TwiceWithSameId_UpdatesInsteadOfDuplicating()
    {
        var list = NewList("Einkauf");
        await _db.Lists.SaveListAsync(list);

        list.Title = "Wocheneinkauf";
        await _db.Lists.SaveListAsync(list);

        var lists = await _db.Lists.GetListsAsync(isActive: true);
        Assert.Single(lists);
        Assert.Equal("Wocheneinkauf", lists[0].Title);
    }

    [Fact]
    public async Task GetListsAsync_FiltersByActiveState_NewestFirst()
    {
        var older = NewList("Alt", createdAt: new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
        var newer = NewList("Neu", createdAt: new DateTime(2026, 12, 2, 8, 0, 0, DateTimeKind.Utc));
        var archived = NewList("Archiv");
        archived.IsActive = false;
        await _db.Lists.SaveListAsync(older);
        await _db.Lists.SaveListAsync(newer);
        await _db.Lists.SaveListAsync(archived);

        var active = await _db.Lists.GetListsAsync(isActive: true);
        var inactive = await _db.Lists.GetListsAsync(isActive: false);

        Assert.Equal(new[] { newer.Id, older.Id }, active.Select(l => l.Id));
        Assert.Equal(archived.Id, Assert.Single(inactive).Id);
    }

    [Fact]
    public async Task GetListAsync_RoundTripsAllProperties()
    {
        var list = NewList("Reise", ListType.Packing);
        list.CreatedByPersonId = Guid.NewGuid();
        await _db.Lists.SaveListAsync(list);

        var loaded = await _db.Lists.GetListAsync(list.Id);

        Assert.NotNull(loaded);
        Assert.Equal(list.Title, loaded!.Title);
        Assert.Equal(ListType.Packing, loaded.Type);
        Assert.Equal(list.CreatedAt, loaded.CreatedAt);
        Assert.Equal(list.CreatedByPersonId, loaded.CreatedByPersonId);
        Assert.True(loaded.IsActive);
        Assert.Null(await _db.Lists.GetListAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task AddItemAsync_AssignsIncreasingSortOrderPerList()
    {
        var first = NewList("A");
        var second = NewList("B");

        var a1 = await AddItemAsync(first.Id, "Milch");
        var a2 = await AddItemAsync(first.Id, "Brot");
        var b1 = await AddItemAsync(second.Id, "Pass");
        var a3 = await AddItemAsync(first.Id, "Butter");

        Assert.Equal(new[] { 0, 1, 2 }, new[] { a1.SortOrder, a2.SortOrder, a3.SortOrder });
        Assert.Equal(0, b1.SortOrder);
    }

    [Fact]
    public async Task AddItemAsync_Concurrently_NeverSharesASortOrder()
    {
        var listId = Guid.NewGuid();

        var items = await Task.WhenAll(Enumerable.Range(0, 20).Select(i => AddItemAsync(listId, $"Eintrag {i}")));

        Assert.Equal(Enumerable.Range(0, 20), items.Select(i => i.SortOrder).Order());
    }

    [Fact]
    public async Task GetItemsAsync_ReturnsOnlyItemsOfTheList_OrderedBySortOrder()
    {
        var listId = Guid.NewGuid();
        await AddItemAsync(listId, "Eins");
        await AddItemAsync(Guid.NewGuid(), "Fremd");
        await AddItemAsync(listId, "Zwei");

        var items = await _db.Lists.GetItemsAsync(listId);

        Assert.Equal(new[] { "Eins", "Zwei" }, items.Select(i => i.Text));
    }

    [Fact]
    public async Task UpdateItemAsync_PersistsCheckedState()
    {
        var item = await AddItemAsync(Guid.NewGuid(), "Milch");
        var checkedAt = new DateTime(2026, 12, 11, 9, 30, 0, DateTimeKind.Utc);
        item.IsChecked = true;
        item.CheckedAt = checkedAt;

        await _db.Lists.UpdateItemAsync(item);

        var loaded = await _db.Lists.GetItemAsync(item.Id);
        Assert.True(loaded!.IsChecked);
        Assert.Equal(checkedAt, loaded.CheckedAt);
    }

    [Fact]
    public async Task UpdateItemAsync_UnknownItem_Throws()
    {
        var item = new ListItem { Id = Guid.NewGuid(), ListId = Guid.NewGuid(), Text = "Nie gespeichert" };

        await Assert.ThrowsAsync<InvalidOperationException>(() => _db.Lists.UpdateItemAsync(item));
    }

    [Fact]
    public async Task GetItemCountsAsync_CountsTotalAndCheckedPerList()
    {
        var listId = Guid.NewGuid();
        var otherId = Guid.NewGuid();
        var done = await AddItemAsync(listId, "Milch");
        await AddItemAsync(listId, "Brot");
        await AddItemAsync(listId, "Butter");
        await AddItemAsync(otherId, "Pass");
        done.IsChecked = true;
        await _db.Lists.UpdateItemAsync(done);

        var counts = await _db.Lists.GetItemCountsAsync();

        Assert.Equal(new ListItemCounts(3, 1), counts[listId]);
        Assert.Equal(new ListItemCounts(1, 0), counts[otherId]);
    }

    private static List NewList(string title, ListType type = ListType.Shopping, DateTime? createdAt = null) => new()
    {
        Id = Guid.NewGuid(),
        Title = title,
        Type = type,
        CreatedAt = createdAt ?? new DateTime(2026, 12, 11, 8, 0, 0, DateTimeKind.Utc)
    };

    private async Task<ListItem> AddItemAsync(Guid listId, string text)
    {
        var item = new ListItem { Id = Guid.NewGuid(), ListId = listId, Text = text };
        await _db.Lists.AddItemAsync(item);
        return item;
    }
}
