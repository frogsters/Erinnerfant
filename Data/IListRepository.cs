using Erinnerfant.Models;

namespace Erinnerfant.Data;

/// <summary>
/// Local persistence for <see cref="List"/> and <see cref="ListItem"/>. Lists are never deleted, single entries can be.
/// </summary>
public interface IListRepository
{
    /// <summary>Gets all lists with the given <see cref="List.IsActive"/> state, newest first.</summary>
    Task<IReadOnlyList<List>> GetListsAsync(bool isActive);

    /// <summary>Gets a list by id, or <c>null</c> if it does not exist.</summary>
    Task<List?> GetListAsync(Guid id);

    /// <summary>Inserts or updates a list.</summary>
    Task SaveListAsync(List list);

    /// <summary>Gets the entry counts per list id; lists without entries are not contained.</summary>
    Task<IReadOnlyDictionary<Guid, ListItemCounts>> GetItemCountsAsync();

    /// <summary>Gets all entries of a list ordered by <see cref="ListItem.SortOrder"/>.</summary>
    Task<IReadOnlyList<ListItem>> GetItemsAsync(Guid listId);

    /// <summary>Gets an entry by id, or <c>null</c> if it does not exist.</summary>
    Task<ListItem?> GetItemAsync(Guid id);

    /// <summary>
    /// Inserts a new entry at the end of its list. <see cref="ListItem.SortOrder"/> is assigned
    /// within the same transaction, so concurrent additions never share a position.
    /// </summary>
    Task AddItemAsync(ListItem item);

    /// <summary>Updates an existing entry.</summary>
    Task UpdateItemAsync(ListItem item);

    /// <summary>Deletes an entry; does nothing if it does not exist. Lists themselves are never deleted.</summary>
    Task DeleteItemAsync(Guid id);

    /// <summary>
    /// Inserts a previously deleted entry again with its own id, state and position (issue #158); does nothing if an
    /// entry with this id already exists.
    /// </summary>
    Task RestoreItemAsync(ListItem item);

    /// <summary>
    /// Gets how often each entry text was used per list type, over active and finished lists.
    /// Texts are trimmed and grouped exactly; case-insensitive merging is left to the caller.
    /// </summary>
    Task<IReadOnlyList<ListItemTextUsage>> GetItemTextUsageAsync();
}
