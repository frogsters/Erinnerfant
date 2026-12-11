using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Recall;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Lists;

/// <summary>
/// Default <see cref="IListService"/> on top of <see cref="IListRepository"/>.
/// </summary>
/// <remarks>
/// Checking off an entry creates an <see cref="Event"/> with <see cref="EventSource.List"/> and schedules
/// its recall, so done errands become part of memory training. Unchecking removes that event again.
/// </remarks>
public sealed class ListService : IListService
{
    private readonly IListRepository _repository;
    private readonly IDatabaseService _database;
    private readonly IPersonRepository _people;
    private readonly IRecallService _recallService;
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
        IRecallService recallService,
        IFeatureFlagService features,
        TimeProvider timeProvider,
        ILogger<ListService> logger)
    {
        _repository = repository;
        _database = database;
        _people = people;
        _recallService = recallService;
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

    private async Task SyncListEventAsync(ListItem item)
    {
        // The check mark is what the user asked for; memory training must never make it fail.
        try
        {
            if (item.IsChecked)
            {
                if (!_features.IsEnabled(FeatureNames.ListRecallEvents))
                {
                    return;
                }

                await CreateListEventAsync(item);
            }
            else
            {
                await DeleteListEventAsync(item.Id);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Updating the recall event of list item {ItemId} failed", item.Id);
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
            Title = string.Format(AppResources.ListEventTitleFormat, list.Title, item.Text),
            Source = EventSource.List,
            SourceReferenceId = item.Id,
            CreatedByPersonId = await GetCurrentPersonIdAsync()
        };

        await _database.SaveEventAsync(evt);
        await _recallService.ScheduleForNewEventAsync(evt);
        _logger.LogDebug("Recall event {EventId} created for list item {ItemId}", evt.Id, item.Id);
    }

    private async Task DeleteListEventAsync(Guid itemId)
    {
        var existing = await _database.GetEventBySourceReferenceAsync(EventSource.List, itemId);
        if (existing is null)
        {
            return;
        }

        await _database.DeleteEventAsync(existing.Id);
        _logger.LogDebug("Recall event {EventId} removed for list item {ItemId}", existing.Id, itemId);
    }

    private async Task<Guid> GetCurrentPersonIdAsync()
    {
        var person = await _people.GetPrimaryPersonAsync();
        return person?.Id ?? Guid.Empty;
    }
}
