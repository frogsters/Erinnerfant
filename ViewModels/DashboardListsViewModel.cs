using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The open lists on the start page (issue #11), after the contacts and places: compact widgets with a preview of the
/// first open entries. A tap opens the list in an overlay over the start page, where entries are checked off directly.
/// </summary>
public sealed partial class DashboardListsViewModel : DashboardWidgetSectionViewModel
{
    private readonly IListService _lists;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IDashboardWidgetSettingsService _widgets;
    private readonly WidgetActionMenuViewModel _menus;

    [ObservableProperty]
    private bool hasNoOpenLists;

    [ObservableProperty]
    private bool isOverlayOpen;

    [ObservableProperty]
    private string overlayTitle = string.Empty;

    [ObservableProperty]
    private string overlaySubtitle = string.Empty;

    [ObservableProperty]
    private string newItemText = string.Empty;

    private Guid? _overlayListId;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardListsViewModel"/> class.
    /// </summary>
    public DashboardListsViewModel(
        IListService lists,
        IFeatureFlagService features,
        INavigationService navigation,
        IDashboardWidgetSettingsService widgets,
        WidgetActionMenuViewModel menus,
        ISettingsService settings,
        IUiDispatcher dispatcher,
        ILogger<DashboardListsViewModel> logger)
        : base(logger, settings, dispatcher, ResponsiveGridColumns.Widgets)
    {
        _lists = lists;
        _features = features;
        _navigation = navigation;
        _widgets = widgets;
        _menus = menus;
    }

    /// <summary>Gets the open lists shown.</summary>
    public ObservableCollection<DashboardListWidgetViewModel> Lists { get; } = new();

    /// <summary>Gets the <see cref="Lists"/> in rows that share the full width, up to two for the text size, for the grid layout.</summary>
    public ObservableCollection<ListWidgetRow> Rows { get; } = new();

    /// <summary>Gets the entries of the list opened in the overlay.</summary>
    public ObservableCollection<DashboardListItemViewModel> OverlayItems { get; } = new();

    /// <summary>Gets a value indicating whether a list counts as open: it has no entries yet or still unchecked ones.</summary>
    public static bool IsOpen(ListSummary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        // Decision: the section is for lists with something left to do, so a list with every entry checked off leaves
        // it; it stays on the full lists page until it is finished there.
        return summary.Counts.Total == 0 || summary.Counts.Checked < summary.Counts.Total;
    }

    /// <summary>
    /// Loads the open lists; the section is hidden only while the lists feature or the section is switched off. Only what changed is updated, so
    /// unchanged widgets keep their instances when the start page appears again (issue #54).
    /// </summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        if (!_features.IsEnabled(FeatureNames.Lists) || !_widgets.Current.ShowListsSection)
        {
            Show([]);
            IsAvailable = false;
            HasNoOpenLists = false;
            return;
        }

        var candidates = new List<DashboardListWidgetViewModel>();
        foreach (var summary in (await _lists.GetActiveListsAsync()).Where(IsOpen))
        {
            var details = await _lists.GetListAsync(summary.List.Id);
            if (details is not null)
            {
                candidates.Add(CreateWidget(details));
            }
        }

        Layout = _widgets.Current.ListsLayout;
        IsAvailable = true;
        Show(DashboardCollectionReconciler.KeepUnchanged(Lists, candidates, (shown, fresh) => shown.ShowsSameAs(fresh)));
        HasNoOpenLists = Lists.Count == 0;
    });

    private void Show(IReadOnlyList<DashboardListWidgetViewModel> lists)
    {
        DashboardCollectionReconciler.Reconcile(Lists, lists);
        ArrangeRows();
    }

    /// <inheritdoc />
    protected override void ArrangeRows() =>
        FillWidgetRows(Rows, Lists, (chunk, columns) => new ListWidgetRow(chunk, columns));

    /// <summary>Hides the overlay without reloading, e.g. when the start page is left.</summary>
    public void DismissOverlay()
    {
        IsOverlayOpen = false;
        OverlayItems.Clear();
        NewItemText = string.Empty;
        _overlayListId = null;
    }

    /// <summary>Closes the overlay; lists whose entries are all checked off leave the section.</summary>
    [RelayCommand]
    private async Task CloseOverlayAsync()
    {
        DismissOverlay();
        await LoadAsync();
    }

    /// <summary>Leaves the overlay for the full list page, e.g. to add entries.</summary>
    [RelayCommand]
    private Task OpenFullListAsync() => RunSafeAsync(async () =>
    {
        if (_overlayListId is not { } listId)
        {
            return;
        }

        DismissOverlay();
        await PushListDetailAsync(listId);
    });

    private DashboardListWidgetViewModel CreateWidget(ListDetails details) =>
        new(details, OpenOverlayAsync, OpenFullListPageAsync, _menus);

    private Task OpenFullListPageAsync(Guid listId) => RunSafeAsync(() => PushListDetailAsync(listId));

    private Task PushListDetailAsync(Guid listId) =>
        _navigation.PushAsync(Routes.ListDetail, ListNavigation.CreateDetailParameters(listId));

    /// <summary>
    /// Adds <see cref="NewItemText"/> to the list shown in the overlay. Decision: entries can be jotted down right in
    /// the overlay, so a missing item never needs a trip to the full list page; blank input is ignored.
    /// </summary>
    [RelayCommand]
    private Task AddItemAsync() => RunSafeAsync(async () =>
    {
        if (_overlayListId is not { } listId || string.IsNullOrWhiteSpace(NewItemText))
        {
            return;
        }

        var item = await _lists.AddItemAsync(listId, NewItemText);
        OverlayItems.Add(new DashboardListItemViewModel(item.Id, item.Text, item.IsChecked, ToggleItemAsync));
        NewItemText = string.Empty;
        await RefreshWidgetAsync(listId);
    });

    private Task OpenOverlayAsync(Guid listId) => RunSafeAsync(async () =>
    {
        var details = await _lists.GetListAsync(listId);
        if (details is null)
        {
            await LoadAsync();
            return;
        }

        _overlayListId = listId;
        OverlayTitle = details.List.Title;
        OverlaySubtitle = ListTypePresentation.GetName(details.List.Type);
        OverlayItems.Clear();

        // Open design question (no setting yet): checked entries stay visible in the overlay, grayed out and struck
        // through, instead of being hidden at once, so a tap by mistake is easy to see and to undo.
        foreach (var item in details.Items.OrderBy(i => i.SortOrder))
        {
            OverlayItems.Add(new DashboardListItemViewModel(item.Id, item.Text, item.IsChecked, ToggleItemAsync));
        }

        IsOverlayOpen = true;
    });

    private async Task ToggleItemAsync(DashboardListItemViewModel item, bool isChecked)
    {
        try
        {
            ErrorMessage = null;
            await _lists.SetItemCheckedAsync(item.Id, isChecked);
            if (_overlayListId is { } listId)
            {
                await RefreshWidgetAsync(listId);
            }
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Checking off a list entry on the start page failed");
            item.Revert(!isChecked);
            ErrorMessage = AppResources.ErrorGeneric;
        }
    }

    private async Task RefreshWidgetAsync(Guid listId)
    {
        var details = await _lists.GetListAsync(listId);
        var index = Lists.ToList().FindIndex(l => l.Id == listId);
        if (details is null || index < 0)
        {
            return;
        }

        var fresh = CreateWidget(details);
        if (Lists[index].ShowsSameAs(fresh))
        {
            return;
        }

        Lists[index] = fresh;
        ArrangeRows();
    }
}
