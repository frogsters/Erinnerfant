using Erinnerfant.Data;
using Erinnerfant.Models;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Lists;

/// <summary>
/// Default <see cref="IListService"/> on top of <see cref="IListRepository"/>.
/// </summary>
public sealed class ListService : IListService
{
    private readonly IListRepository _repository;
    private readonly IDatabaseService _database;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ListService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListService"/> class.
    /// </summary>
    public ListService(
        IListRepository repository,
        IDatabaseService database,
        TimeProvider timeProvider,
        ILogger<ListService> logger)
    {
        _repository = repository;
        _database = database;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public async Task<List> CreateListAsync(string title, ListType type)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        var list = new List
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Type = type,
            CreatedAt = UtcNow,
            CreatedByPersonId = await GetCurrentPersonIdAsync(),
            IsActive = true
        };

        await _repository.SaveListAsync(list);
        _logger.LogInformation("List {ListId} of type {ListType} created", list.Id, type);
        return list;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ListSummary>> GetActiveListsAsync()
    {
        var lists = await _repository.GetListsAsync(isActive: true);
        var counts = await _repository.GetItemCountsAsync();
        return lists
            .Select(l => new ListSummary(l, counts.GetValueOrDefault(l.Id, ListItemCounts.Empty)))
            .ToArray();
    }

    /// <inheritdoc />
    public async Task<ListDetails?> GetListAsync(Guid listId)
    {
        var list = await _repository.GetListAsync(listId);
        if (list is null)
        {
            return null;
        }

        var items = await _repository.GetItemsAsync(listId);
        return new ListDetails(list, items);
    }

    /// <inheritdoc />
    public async Task<ListItem> AddItemAsync(Guid listId, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var list = await GetExistingListAsync(listId);
        if (!list.IsActive)
        {
            throw new InvalidOperationException($"List {listId} has been finished and cannot be changed.");
        }

        var item = new ListItem
        {
            Id = Guid.NewGuid(),
            ListId = listId,
            Text = text.Trim()
        };

        await _repository.AddItemAsync(item);
        _logger.LogDebug("Item {ItemId} added to list {ListId} at position {SortOrder}", item.Id, listId, item.SortOrder);
        return item;
    }

    /// <inheritdoc />
    public async Task<ListItem> SetItemCheckedAsync(Guid itemId, bool isChecked)
    {
        var item = await _repository.GetItemAsync(itemId)
            ?? throw new KeyNotFoundException($"List item {itemId} does not exist.");

        if (item.IsChecked == isChecked)
        {
            return item;
        }

        item.IsChecked = isChecked;
        item.CheckedAt = isChecked ? UtcNow : null;
        await _repository.UpdateItemAsync(item);
        _logger.LogInformation("Item {ItemId} {State}", item.Id, isChecked ? "checked" : "unchecked");
        return item;
    }

    /// <inheritdoc />
    public async Task ArchiveListAsync(Guid listId)
    {
        var list = await GetExistingListAsync(listId);
        if (!list.IsActive)
        {
            return;
        }

        list.IsActive = false;
        await _repository.SaveListAsync(list);
        _logger.LogInformation("List {ListId} finished", listId);
    }

    private async Task<List> GetExistingListAsync(Guid listId) =>
        await _repository.GetListAsync(listId)
            ?? throw new KeyNotFoundException($"List {listId} does not exist.");

    private async Task<Guid> GetCurrentPersonIdAsync()
    {
        var person = await _database.GetPrimaryPersonAsync();
        return person?.Id ?? Guid.Empty;
    }
}
