using Erinnerfant.Models;

namespace Erinnerfant.Services.Lists;

/// <summary>
/// Use cases of simple lists: create, add, edit and delete entries, check them off and finish the list.
/// </summary>
public interface IListService
{
    /// <summary>Largest number of entry suggestions offered while typing.</summary>
    const int MaxSuggestionCount = 5;

    /// <summary>Creates a new active list owned by the primary user.</summary>
    /// <param name="title">Title; surrounding whitespace is removed.</param>
    /// <param name="type">Kind of list.</param>
    /// <exception cref="ArgumentException"><paramref name="title"/> is empty or whitespace.</exception>
    Task<List> CreateListAsync(string title, ListType type);

    /// <summary>Gets all active lists with their progress, newest first.</summary>
    Task<IReadOnlyList<ListSummary>> GetActiveListsAsync();

    /// <summary>Gets a list with its entries, or <c>null</c> if it does not exist.</summary>
    Task<ListDetails?> GetListAsync(Guid listId);

    /// <summary>Adds an entry at the end of an active list.</summary>
    /// <param name="listId">The list to add to.</param>
    /// <param name="text">Entry text; surrounding whitespace is removed.</param>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or whitespace.</exception>
    /// <exception cref="KeyNotFoundException">The list does not exist.</exception>
    /// <exception cref="InvalidOperationException">The list has already been finished.</exception>
    Task<ListItem> AddItemAsync(Guid listId, string text);

    /// <summary>
    /// Checks an entry off or unchecks it; setting the current state again has no effect.
    /// Checking creates a diary <see cref="Event"/> with <see cref="EventSource.List"/>, unchecking removes it.
    /// </summary>
    /// <param name="itemId">The entry.</param>
    /// <param name="isChecked">The new state.</param>
    /// <returns>The updated entry.</returns>
    /// <exception cref="KeyNotFoundException">The entry does not exist.</exception>
    Task<ListItem> SetItemCheckedAsync(Guid itemId, bool isChecked);

    /// <summary>
    /// Changes the text of an entry of an active list; the diary event of a checked entry takes the new text too.
    /// </summary>
    /// <param name="itemId">The entry.</param>
    /// <param name="text">New text; surrounding whitespace is removed.</param>
    /// <returns>The updated entry.</returns>
    /// <exception cref="ArgumentException"><paramref name="text"/> is empty or whitespace.</exception>
    /// <exception cref="KeyNotFoundException">The entry or its list does not exist.</exception>
    /// <exception cref="InvalidOperationException">The list has already been finished.</exception>
    Task<ListItem> UpdateItemTextAsync(Guid itemId, string text);

    /// <summary>Deletes an entry of an active list together with the diary event of a checked entry.</summary>
    /// <param name="itemId">The entry.</param>
    /// <exception cref="KeyNotFoundException">The entry or its list does not exist.</exception>
    /// <exception cref="InvalidOperationException">The list has already been finished.</exception>
    Task DeleteItemAsync(Guid itemId);

    /// <summary>
    /// Deletes an entry like <see cref="DeleteItemAsync"/> and returns it, so "Rückgängig" can restore it with
    /// <see cref="RestoreItemAsync"/> (issue #158).
    /// </summary>
    /// <returns>The deleted entry with its state and position.</returns>
    /// <exception cref="KeyNotFoundException">The entry or its list does not exist.</exception>
    /// <exception cref="InvalidOperationException">The list has already been finished.</exception>
    Task<ListItem> DeleteItemForUndoAsync(Guid itemId);

    /// <summary>
    /// Restores an entry deleted by <see cref="DeleteItemForUndoAsync"/> at its former position, with its checked state
    /// and, if it was checked, its diary event (issue #158). Does nothing if the entry exists again.
    /// </summary>
    /// <exception cref="KeyNotFoundException">The list does not exist.</exception>
    /// <exception cref="InvalidOperationException">The list has already been finished.</exception>
    Task RestoreItemAsync(ListItem item);

    /// <summary>
    /// Suggests entry texts for <paramref name="query"/> from entries of all lists, including finished ones.
    /// Entries still open in the list itself are not suggested. See <see cref="ListItemSuggestionRanker"/>
    /// for the ranking.
    /// </summary>
    /// <param name="listId">The list the entry is added to.</param>
    /// <param name="query">Text typed so far; no suggestions while it is empty or whitespace.</param>
    /// <param name="maxResults">Maximum number of suggestions, between 1 and <see cref="MaxSuggestionCount"/>.</param>
    /// <param name="cancellationToken">Cancels the lookup, e.g. when the user keeps typing.</param>
    /// <returns>Up to <paramref name="maxResults"/> suggestions, best first.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxResults"/> is out of range.</exception>
    /// <exception cref="KeyNotFoundException">The list does not exist.</exception>
    Task<IReadOnlyList<string>> GetItemSuggestionsAsync(
        Guid listId,
        string? query,
        int maxResults = MaxSuggestionCount,
        CancellationToken cancellationToken = default);

    /// <summary>Finishes a list: it becomes inactive and is hidden, but is never deleted.</summary>
    /// <exception cref="KeyNotFoundException">The list does not exist.</exception>
    Task ArchiveListAsync(Guid listId);
}
