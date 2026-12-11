using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Lists;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of one list: add entries by text or voice, check them off and finish the list.
/// </summary>
public partial class ListDetailViewModel : ViewModelBase, IQueryAttributable
{
    private const string ListIdParameter = "listId";

    private readonly IListService _listService;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private Guid _listId;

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
    private string statusMessage = AppResources.ListDetailAddQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListDetailViewModel"/> class.
    /// </summary>
    public ListDetailViewModel(
        IListService listService,
        VoiceInputViewModel voice,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<ListDetailViewModel> logger)
        : base(logger)
    {
        _listService = listService;
        _navigation = navigation;
        _dialogs = dialogs;
        Voice = voice;
    }

    /// <summary>Gets the speech input behind the microphone button.</summary>
    public VoiceInputViewModel Voice { get; }

    /// <summary>Gets the entries in list order; checked entries stay in place.</summary>
    public ObservableCollection<ListItemViewModel> Items { get; } = new();

    /// <summary>Creates the navigation parameters that open the list <paramref name="listId"/>.</summary>
    public static IDictionary<string, object> CreateParameters(Guid listId) =>
        new Dictionary<string, object> { [ListIdParameter] = listId };

    /// <inheritdoc />
    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue(ListIdParameter, out var value) && value is Guid listId)
        {
            _listId = listId;
        }
    }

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

        Items.Clear();
        foreach (var item in details.Items)
        {
            Items.Add(new ListItemViewModel(item, ToggleItemAsync));
        }

        HasNoItems = Items.Count == 0;
    });

    [RelayCommand]
    private Task AddItemAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(NewItemText))
        {
            StatusMessage = AppResources.ListDetailTextRequired;
            return;
        }

        var item = await _listService.AddItemAsync(_listId, NewItemText);
        Items.Add(new ListItemViewModel(item, ToggleItemAsync));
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

    private Task ToggleItemAsync(ListItemViewModel item) => RunSafeAsync(async () =>
    {
        var updated = await _listService.SetItemCheckedAsync(item.Id, !item.IsChecked);
        item.IsChecked = updated.IsChecked;
    });
}
