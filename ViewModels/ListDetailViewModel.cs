using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of one list: add entries by text or voice, check them off and finish the list.
/// </summary>
public partial class ListDetailViewModel : ViewModelBase
{
    private const string ListIdParameter = ListNavigation.ListIdParameter;

    /// <summary>Pause after the last keystroke before suggestions are looked up, so fast typing never flickers.</summary>
    private static readonly TimeSpan SuggestionDelay = TimeSpan.FromMilliseconds(200);

    private readonly IListService _listService;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private readonly object _undoLock = new();
    private Guid _listId;
    private CancellationTokenSource? _suggestionsCts;
    private ITimer? _undoTimer;
    private ListItem? _deletedItem;
    private int _undoVersion;

    [ObservableProperty]
    private string listTitle = string.Empty;

    [ObservableProperty]
    private string typeName = string.Empty;

    [ObservableProperty]
    private string typeGlyph = string.Empty;

    [ObservableProperty]
    private bool isActive;

    [ObservableProperty]
    private bool hasNoItems;

    [ObservableProperty]
    private string newItemText = string.Empty;

    [ObservableProperty]
    private bool hasSuggestions;

    [ObservableProperty]
    private string statusMessage = AppResources.ListDetailAddQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListDetailViewModel"/> class.
    /// </summary>
    public ListDetailViewModel(
        IListService listService,
        VoiceInputViewModel voice,
        INavigationService navigation,
        IDialogService dialogs,
        IUiDispatcher dispatcher,
        TimeProvider timeProvider,
        ILogger<ListDetailViewModel> logger)
        : base(logger)
    {
        _listService = listService;
        _navigation = navigation;
        _dialogs = dialogs;
        _dispatcher = dispatcher;
        _time = timeProvider;
        Voice = voice;
    }

    /// <summary>How long the "Rückgängig" bar stays after a swipe deleted an entry (issue #158).</summary>
    public static readonly TimeSpan UndoDuration = TimeSpan.FromSeconds(7);

    /// <summary>Gets a value indicating whether the "Rückgängig" bar is shown.</summary>
    public bool IsUndoVisible => _deletedItem is not null;

    /// <summary>Gets the text of the "Rückgängig" bar.</summary>
    public string UndoText { get; private set; } = string.Empty;

    /// <summary>Gets the speech input behind the microphone button.</summary>
    public VoiceInputViewModel Voice { get; }

    /// <summary>Gets the action sheet of the entries (issue #107).</summary>
    public WidgetActionMenuViewModel Menus { get; } = new();

    /// <summary>Gets the entries in list order; checked entries stay in place.</summary>
    public ObservableCollection<ListItemViewModel> Items { get; } = new();

    /// <summary>Gets up to five entries used before that match the text typed so far.</summary>
    public ObservableCollection<ItemSuggestionViewModel> Suggestions { get; } = new();

    /// <summary>Creates the navigation parameters that open the list <paramref name="listId"/>.</summary>
    public static IDictionary<string, object> CreateParameters(Guid listId) => ListNavigation.CreateDetailParameters(listId);

    /// <summary>Selects the list that <see cref="LoadCommand"/> shows.</summary>
    /// <param name="listId">The list id.</param>
    public void Initialize(Guid listId) => _listId = listId;

    /// <summary>Loads the list and its entries.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var details = await _listService.GetListAsync(_listId);
        if (details is null)
        {
            Logger.LogWarning("List {ListId} not found", _listId);
            IsActive = false;
            ErrorMessage = AppResources.ListNotFound;
            return;
        }

        ListTitle = details.List.Title;
        TypeName = ListTypePresentation.GetName(details.List.Type);
        TypeGlyph = ListTypePresentation.GetGlyph(details.List.Type);
        IsActive = details.List.IsActive;

        Menus.CloseAll();
        Items.Clear();
        foreach (var item in details.Items)
        {
            Items.Add(CreateItem(item));
        }

        HasNoItems = Items.Count == 0;
    });

    [RelayCommand]
    private Task AddItemAsync() => AddAsync(NewItemText);

    private Task AddAsync(string text) => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            StatusMessage = AppResources.ListDetailTextRequired;
            return;
        }

        var item = await _listService.AddItemAsync(_listId, text);
        Items.Add(CreateItem(item));
        HasNoItems = false;
        NewItemText = string.Empty;
        StatusMessage = AppResources.ListDetailAddQuestion;
    });

    /// <summary>Starts listening, or stops it when already listening.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task ToggleVoiceInputAsync()
    {
        if (Voice.IsListening)
        {
            Voice.Stop();
            return;
        }

        await RunSafeAsync(ListenAsync);
    }

    [RelayCommand]
    private Task FinishListAsync() => RunSafeAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.ListFinishConfirmTitle,
            string.Format(AppResources.ListFinishConfirmMessage, ListTitle),
            AppResources.ListFinishConfirmAccept,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _listService.ArchiveListAsync(_listId);
        IsActive = false;
        await _navigation.GoBackAsync();
    });

    partial void OnNewItemTextChanged(string value) => _ = UpdateSuggestionsAsync(value);

    /// <summary>
    /// Looks up suggestions for <paramref name="query"/> after a short pause. Every keystroke cancels the
    /// previous lookup, so only the latest text is shown. Runs on the UI thread; failures only hide suggestions.
    /// </summary>
    private async Task UpdateSuggestionsAsync(string query)
    {
        _suggestionsCts?.Cancel();
        if (string.IsNullOrWhiteSpace(query) || !IsActive)
        {
            _suggestionsCts = null;
            ShowSuggestions([]);
            return;
        }

        using var cts = new CancellationTokenSource();
        _suggestionsCts = cts;
        try
        {
            await Task.Delay(SuggestionDelay, cts.Token);
            var suggestions = await _listService.GetItemSuggestionsAsync(_listId, query, cancellationToken: cts.Token);
            if (!cts.IsCancellationRequested)
            {
                ShowSuggestions(suggestions);
            }
        }
        catch (OperationCanceledException)
        {
            // Superseded by newer input.
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Loading entry suggestions for list {ListId} failed", _listId);
            ShowSuggestions([]);
        }
        finally
        {
            if (ReferenceEquals(_suggestionsCts, cts))
            {
                _suggestionsCts = null;
            }
        }
    }

    private void ShowSuggestions(IReadOnlyList<string> texts)
    {
        if (Suggestions.Select(s => s.Text).SequenceEqual(texts, StringComparer.Ordinal))
        {
            return;
        }

        Suggestions.Clear();
        foreach (var text in texts)
        {
            Suggestions.Add(new ItemSuggestionViewModel(text, AddAsync));
        }

        HasSuggestions = Suggestions.Count > 0;
    }

    private async Task ListenAsync()
    {
        if (!await Voice.RequestPermissionsAsync())
        {
            StatusMessage = AppResources.VoiceMicrophoneDenied;
            return;
        }

        StatusMessage = AppResources.VoiceListening;
        var status = await Voice.ListenAsync(NewItemText, text => NewItemText = text);
        StatusMessage = status switch
        {
            VoiceInputStatus.Recognized => AppResources.ListDetailVoiceRecognized,
            VoiceInputStatus.NotRecognized => AppResources.VoiceNotRecognized,
            _ => AppResources.ListDetailAddQuestion
        };
    }

    private ListItemViewModel CreateItem(ListItem item) => IsActive
        ? new ListItemViewModel(item, Menus, ToggleItemAsync, EditItemAsync, DeleteItemAsync, SwipeDeleteItemAsync)
        : new ListItemViewModel(item, Menus, ToggleItemAsync);

    private Task EditItemAsync(ListItemViewModel item) => RunSafeAsync(async () =>
    {
        var text = await _dialogs.PromptAsync(
            AppResources.ListItemEditTitle,
            AppResources.ListItemEditMessage,
            AppResources.ListItemEditAccept,
            AppResources.CommonCancel,
            item.Text);
        if (text is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(text))
        {
            StatusMessage = AppResources.ListDetailTextRequired;
            return;
        }

        var updated = await _listService.UpdateItemTextAsync(item.Id, text);
        item.Text = updated.Text;
        StatusMessage = AppResources.ListDetailAddQuestion;
    });

    private Task DeleteItemAsync(ListItemViewModel item) => RunSafeAsync(async () =>
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.ListItemDeleteTitle,
            string.Format(CultureInfo.CurrentCulture, AppResources.ListItemDeleteMessageFormat, item.Text),
            AppResources.ListItemDeleteAccept,
            AppResources.CommonCancel);
        if (!confirmed)
        {
            return;
        }

        await _listService.DeleteItemAsync(item.Id);
        Items.Remove(item);
        HasNoItems = Items.Count == 0;
    });

    private Task SwipeDeleteItemAsync(ListItemViewModel item) => RunSafeAsync(async () =>
    {
        var deleted = await _listService.DeleteItemForUndoAsync(item.Id);
        Items.Remove(item);
        HasNoItems = Items.Count == 0;
        ShowUndo(deleted);
    });

    /// <summary>Restores the entry deleted by the last swipe and hides the "Rückgängig" bar.</summary>
    [RelayCommand]
    private Task UndoDeleteAsync() => RunSafeAsync(async () =>
    {
        ListItem? deleted;
        lock (_undoLock)
        {
            deleted = _deletedItem;
        }

        HideUndo();
        if (deleted is null)
        {
            return;
        }

        await _listService.RestoreItemAsync(deleted);
        await ReloadItemsAsync();
    });

    /// <summary>Hides the "Rückgängig" bar, e.g. when the page is left; the deletion stays.</summary>
    public void DismissUndo() => HideUndo();

    private void ShowUndo(ListItem deleted)
    {
        lock (_undoLock)
        {
            _undoTimer?.Dispose();
            _deletedItem = deleted;
            var version = ++_undoVersion;
            _undoTimer = _time.CreateTimer(_ => _dispatcher.Post(() => HideUndo(version)), null, UndoDuration, Timeout.InfiniteTimeSpan);
        }

        UndoText = string.Format(CultureInfo.CurrentCulture, AppResources.ListItemUndoDeletedFormat, deleted.Text);
        NotifyUndo();
    }

    private void HideUndo(int? version = null)
    {
        lock (_undoLock)
        {
            if (version is { } v && v != _undoVersion)
            {
                return;
            }

            _undoTimer?.Dispose();
            _undoTimer = null;
            _deletedItem = null;
        }

        NotifyUndo();
    }

    private void NotifyUndo()
    {
        OnPropertyChanged(nameof(IsUndoVisible));
        OnPropertyChanged(nameof(UndoText));
    }

    private async Task ReloadItemsAsync()
    {
        var details = await _listService.GetListAsync(_listId);
        if (details is null)
        {
            return;
        }

        Items.Clear();
        foreach (var item in details.Items)
        {
            Items.Add(CreateItem(item));
        }

        HasNoItems = Items.Count == 0;
    }

    private Task ToggleItemAsync(ListItemViewModel item) => RunSafeAsync(async () =>
    {
        var updated = await _listService.SetItemCheckedAsync(item.Id, !item.IsChecked);
        item.IsChecked = updated.IsChecked;
    });
}
