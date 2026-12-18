using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Lists;

/// <summary>
/// Default <see cref="IListService"/> on top of <see cref="IListRepository"/>.
/// </summary>
/// <remarks>
/// Checking off an entry creates an <see cref="Event"/> with <see cref="EventSource.List"/>, so done errands
/// appear in the diary. Unchecking or deleting the entry removes that event again, editing renames it.
/// </remarks>
public sealed class ListService : IListService
{
    private readonly IListRepository _repository;
    private readonly IDatabaseService _database;
    private readonly IPersonRepository _people;
    private readonly IFeatureFlagService _features;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ListService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListService"/> class.
    /// </summary>
    public ListService(
        IListRepository repository,
        IDatabaseService database,
        IPersonRepository people,
        IFeatureFlagService features,
        TimeProvider timeProvider,
        ILogger<ListService> logger)
    {
        _repository = repository;
        _database = database;
        _people = people;
        _features = features;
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
        await SyncListEventAsync(item);

        _logger.LogInformation("Item {ItemId} {State}", item.Id, isChecked ? "checked" : "unchecked");
        return item;
    }

    /// <inheritdoc />
    public async Task<ListItem> UpdateItemTextAsync(Guid itemId, string text)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(text);

        var (item, list) = await GetChangeableItemAsync(itemId);
        var trimmed = text.Trim();
        if (item.Text == trimmed)
        {
            return item;
        }

        item.Text = trimmed;
        await _repository.UpdateItemAsync(item);
        if (item.IsChecked)
        {
            await RunDiaryUpdateAsync(item.Id, () => RenameListEventAsync(item, list));
        }

        _logger.LogInformation("Item {ItemId} edited", item.Id);
        return item;
    }

    /// <inheritdoc />
    public async Task DeleteItemAsync(Guid itemId)
    {
        await DeleteItemForUndoAsync(itemId);
    }

    /// <inheritdoc />
    public async Task<ListItem> DeleteItemForUndoAsync(Guid itemId)
    {
        var (item, _) = await GetChangeableItemAsync(itemId);
        await _repository.DeleteItemAsync(item.Id);
        await RunDiaryUpdateAsync(item.Id, () => DeleteListEventAsync(item.Id));
        _logger.LogInformation("Item {ItemId} deleted from list {ListId}", item.Id, item.ListId);
        return item;
    }

    /// <inheritdoc />
    public async Task RestoreItemAsync(ListItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        var list = await GetExistingListAsync(item.ListId);
        if (!list.IsActive)
        {
            throw new InvalidOperationException($"List {list.Id} has already been finished.");
        }

        if (await _repository.GetItemAsync(item.Id) is not null)
        {
            return;
        }

        await _repository.RestoreItemAsync(item);
        if (item.IsChecked)
        {
            await SyncListEventAsync(item);
        }

        _logger.LogInformation("Item {ItemId} restored in list {ListId}", item.Id, item.ListId);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GetItemSuggestionsAsync(
        Guid listId,
        string? query,
        int maxResults = IListService.MaxSuggestionCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxResults);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxResults, IListService.MaxSuggestionCount);

        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var list = await GetExistingListAsync(listId);
        cancellationToken.ThrowIfCancellationRequested();

        var openTexts = (await _repository.GetItemsAsync(listId))
            .Where(i => !i.IsChecked)
            .Select(i => i.Text);
        cancellationToken.ThrowIfCancellationRequested();

        var usage = await _repository.GetItemTextUsageAsync();
        cancellationToken.ThrowIfCancellationRequested();

        return ListItemSuggestionRanker.Rank(usage, list.Type, query, openTexts, maxResults);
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

    /// <summary>Gets an entry with its list and makes sure the list may still be changed.</summary>
    private async Task<(ListItem Item, List List)> GetChangeableItemAsync(Guid itemId)
    {
        var item = await _repository.GetItemAsync(itemId)
            ?? throw new KeyNotFoundException($"List item {itemId} does not exist.");
        var list = await GetExistingListAsync(item.ListId);
        if (!list.IsActive)
        {
            throw new InvalidOperationException($"List {list.Id} has been finished and cannot be changed.");
        }

        return (item, list);
    }

    private Task SyncListEventAsync(ListItem item) => RunDiaryUpdateAsync(item.Id, async () =>
    {
        if (!item.IsChecked)
        {
            await DeleteListEventAsync(item.Id);
        }
        else if (_features.IsEnabled(FeatureNames.ListDiaryEvents))
        {
            await CreateListEventAsync(item);
        }
    });

    /// <summary>Runs <paramref name="update"/> on the diary event of an entry and logs a failure instead of throwing.</summary>
    private async Task RunDiaryUpdateAsync(Guid itemId, Func<Task> update)
    {
        // The change to the list is what the user asked for; the diary event must never make it fail.
        try
        {
            await update();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating the diary event of list item {ItemId} failed", itemId);
        }
    }

    private async Task CreateListEventAsync(ListItem item)
    {
        var existing = await _database.GetEventBySourceReferenceAsync(EventSource.List, item.Id);
        if (existing is not null)
        {
            return;
        }

        var list = await GetExistingListAsync(item.ListId);
        var evt = new Event
        {
            Id = Guid.NewGuid(),
            Date = _timeProvider.GetLocalNow().Date,
            LoggedAtUtc = _timeProvider.GetUtcNow().UtcDateTime,
            Title = FormatEventTitle(list, item),
            Source = EventSource.List,
            SourceReferenceId = item.Id,
            CreatedByPersonId = await GetCurrentPersonIdAsync()
        };

        await _database.SaveEventAsync(evt);
        _logger.LogDebug("Diary event {EventId} created for list item {ItemId}", evt.Id, item.Id);
    }

    private async Task RenameListEventAsync(ListItem item, List list)
    {
        var existing = await _database.GetEventBySourceReferenceAsync(EventSource.List, item.Id);
        if (existing is null)
        {
            return;
        }

        existing.Title = FormatEventTitle(list, item);
        await _database.UpdateEventAsync(existing);
        _logger.LogDebug("Diary event {EventId} renamed for list item {ItemId}", existing.Id, item.Id);
    }

    private static string FormatEventTitle(List list, ListItem item) =>
        string.Format(AppResources.ListEventTitleFormat, list.Title, item.Text);

    private async Task DeleteListEventAsync(Guid itemId)
    {
        var existing = await _database.GetEventBySourceReferenceAsync(EventSource.List, itemId);
        if (existing is null)
        {
            return;
        }

        await _database.DeleteEventAsync(existing.Id);
        _logger.LogDebug("Diary event {EventId} removed for list item {ItemId}", existing.Id, itemId);
    }

    private async Task<Guid> GetCurrentPersonIdAsync()
    {
        var person = await _people.GetPrimaryPersonAsync();
        return person?.Id ?? Guid.Empty;
    }
}
