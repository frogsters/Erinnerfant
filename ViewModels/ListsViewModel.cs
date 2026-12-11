using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services;
using Erinnerfant.Services.Lists;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the list overview showing all active lists.
/// </summary>
public partial class ListsViewModel : ViewModelBase
{
    private readonly IListService _listService;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private IReadOnlyList<ListCardViewModel> lists = Array.Empty<ListCardViewModel>();

    [ObservableProperty]
    private bool hasNoLists;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListsViewModel"/> class.
    /// </summary>
    public ListsViewModel(
        IListService listService,
        INavigationService navigation,
        ILogger<ListsViewModel> logger)
        : base(logger)
    {
        _listService = listService;
        _navigation = navigation;
    }

    /// <summary>Loads the active lists.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var summaries = await _listService.GetActiveListsAsync();
        Lists = summaries.Select(s => new ListCardViewModel(s, OpenListAsync)).ToArray();
        HasNoLists = Lists.Count == 0;
    });

    [RelayCommand]
    private Task CreateListAsync() => RunSafeAsync(() => _navigation.PushAsync(Routes.CreateList));

    private Task OpenListAsync(Guid listId) =>
        RunSafeAsync(() => _navigation.PushAsync(Routes.ListDetail, ListDetailViewModel.CreateParameters(listId)));
}
