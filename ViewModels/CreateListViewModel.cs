using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Lists;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model for creating a new list with a title and a type.
/// </summary>
public partial class CreateListViewModel : ViewModelBase
{
    private const ListType DefaultType = ListType.Shopping;

    private readonly IListService _listService;
    private readonly INavigationService _navigation;
    private ListType _selectedType = DefaultType;

    [ObservableProperty]
    private string listTitle = string.Empty;

    [ObservableProperty]
    private string statusMessage = AppResources.CreateListNameQuestion;

    /// <summary>
    /// Initializes a new instance of the <see cref="CreateListViewModel"/> class.
    /// </summary>
    public CreateListViewModel(
        IListService listService,
        INavigationService navigation,
        ILogger<CreateListViewModel> logger)
        : base(logger)
    {
        _listService = listService;
        _navigation = navigation;
        TypeGroup = new ChoiceGroupViewModel(
            AppResources.CreateListTypeQuestion,
            DefaultType,
            ListTypePresentation.All.Select(t =>
                new Choice(ListTypePresentation.GetName(t), t, ListTypePresentation.GetGlyph(t))),
            value => _selectedType = (ListType)value);
    }

    /// <summary>Gets the list type choices.</summary>
    public ChoiceGroupViewModel TypeGroup { get; }

    [RelayCommand]
    private Task SaveAsync() => RunSafeAsync(async () =>
    {
        if (string.IsNullOrWhiteSpace(ListTitle))
        {
            StatusMessage = AppResources.CreateListNameRequired;
            return;
        }

        var list = await _listService.CreateListAsync(ListTitle, _selectedType);
        await _navigation.ReplaceAsync(Routes.ListDetail, ListDetailViewModel.CreateParameters(list.Id));
    });

    [RelayCommand]
    private Task CancelAsync() => RunSafeAsync(_navigation.GoBackAsync);
}
