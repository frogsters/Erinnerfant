using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.HomeWidgets.Providers;
using Erinnerfant.Services.Photos;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// One row in the caregiver live preview of the start page (issues #149, #159).
/// Exposes mutually exclusive shape flags so the preview renders real card geometry instead of a text list.
/// </summary>
public sealed class HomeWidgetPreviewRow
{
    /// <summary>Initializes a new instance of the <see cref="HomeWidgetPreviewRow"/> class.</summary>
    public HomeWidgetPreviewRow(HomeWidgetPreviewItem first, HomeWidgetPreviewItem? second = null)
    {
        First = first;
        Second = second;
    }

    /// <summary>Gets the primary (or sole) preview block.</summary>
    public HomeWidgetPreviewItem First { get; }

    /// <summary>Gets the optional second paired half-width preview block.</summary>
    public HomeWidgetPreviewItem? Second { get; }

    /// <summary>Gets a value indicating whether two half-width blocks share this preview row side by side.</summary>
    public bool IsPaired => Second is not null;

    /// <summary>Gets a value indicating whether a single half-width block stands alone in this row.</summary>
    public bool IsLoneSmall => Second is null && First.IsSmall;

    /// <summary>Gets a value indicating whether a single full-width standard-height block fills this row.</summary>
    public bool IsSingleWide => Second is null && !First.IsSmall && !First.IsTall;

    /// <summary>Gets a value indicating whether a single full-width tall block fills this row.</summary>
    public bool IsSingleTall => Second is null && First.IsTall;

    /// <summary>Gets a value indicating whether a single block occupies this preview row.</summary>
    public bool IsSingle => Second is null;
}

/// <summary>
/// One block in the sticky caregiver live preview (issues #149, #159).
/// </summary>
public sealed record HomeWidgetPreviewItem(string Glyph, string Title, HomeWidgetSize Size)
{
    /// <summary>Gets a value indicating whether this preview block uses the half-width shape.</summary>
    public bool IsSmall => Size == HomeWidgetSize.Small;

    /// <summary>Gets a value indicating whether this preview block uses the tall full-width shape.</summary>
    public bool IsTall => Size == HomeWidgetSize.Large;
}

/// <summary>
/// One configurable widget entry in the caregiver's active widget list (issues #149, #159).
/// </summary>
public sealed partial class HomeWidgetEditorItemViewModel : ObservableObject
{
    private readonly Func<HomeWidgetEditorItemViewModel, bool, Task> _onVisibilityChanged;
    private bool _suppressVisibilityCallback;

    [ObservableProperty]
    private bool isVisible;

    [ObservableProperty]
    private string detailText = string.Empty;

    [ObservableProperty]
    private string sizeLabel = string.Empty;

    /// <summary>Initializes a new instance of the <see cref="HomeWidgetEditorItemViewModel"/> class.</summary>
    public HomeWidgetEditorItemViewModel(
        HomeWidgetInstance instance,
        HomeWidgetDescriptor descriptor,
        int index,
        int count,
        Func<HomeWidgetEditorItemViewModel, int, Task> onMove,
        Func<HomeWidgetEditorItemViewModel, HomeWidgetSize, Task> onSelectSize,
        Func<HomeWidgetEditorItemViewModel, bool, Task> onVisibilityChanged,
        Func<HomeWidgetEditorItemViewModel, Task> onConfigure,
        Func<HomeWidgetEditorItemViewModel, Task> onRemove)
    {
        Instance = instance;
        Descriptor = descriptor;
        _onVisibilityChanged = onVisibilityChanged;
        _suppressVisibilityCallback = true;
        isVisible = instance.IsVisible;
        _suppressVisibilityCallback = false;

        EffectiveSize = ResolveEffectiveSize(instance.Size, descriptor);
        PositionText = (index + 1).ToString(CultureInfo.CurrentCulture);
        CanMoveUp = index > 0;
        CanMoveDown = index < count - 1;
        ShowSizePicker = descriptor.AllowedSizes.Count > 1;
        SupportsSmall = descriptor.AllowedSizes.Contains(HomeWidgetSize.Small);
        SupportsWide = descriptor.AllowedSizes.Contains(HomeWidgetSize.Wide);
        SupportsLarge = descriptor.AllowedSizes.Contains(HomeWidgetSize.Large);
        IsSmallSelected = EffectiveSize == HomeWidgetSize.Small;
        IsWideSelected = EffectiveSize == HomeWidgetSize.Wide;
        IsLargeSelected = EffectiveSize == HomeWidgetSize.Large;
        IsConfigurable = descriptor.IsConfigurable;
        SizeLabel = FormatSize(EffectiveSize);
        DetailText = BuildDetail(instance, descriptor);

        MoveUpCommand = new AsyncRelayCommand(() => onMove(this, -1), () => CanMoveUp);
        MoveDownCommand = new AsyncRelayCommand(() => onMove(this, +1), () => CanMoveDown);
        SelectSmallCommand = new AsyncRelayCommand(() => onSelectSize(this, HomeWidgetSize.Small), () => SupportsSmall);
        SelectWideCommand = new AsyncRelayCommand(() => onSelectSize(this, HomeWidgetSize.Wide), () => SupportsWide);
        SelectLargeCommand = new AsyncRelayCommand(() => onSelectSize(this, HomeWidgetSize.Large), () => SupportsLarge);
        ConfigureCommand = new AsyncRelayCommand(() => onConfigure(this), () => IsConfigurable);
        RemoveCommand = new AsyncRelayCommand(() => onRemove(this));
    }

    /// <summary>Gets the underlying SQLite instance.</summary>
    public HomeWidgetInstance Instance { get; }

    /// <summary>Gets the widget descriptor.</summary>
    public HomeWidgetDescriptor Descriptor { get; }

    /// <summary>Gets the effective size normalized to <see cref="HomeWidgetDescriptor.AllowedSizes"/>.</summary>
    public HomeWidgetSize EffectiveSize { get; }

    /// <summary>Gets the 1-based position label.</summary>
    public string PositionText { get; }

    /// <summary>Gets the widget icon glyph.</summary>
    public string Glyph => Descriptor.Glyph;

    /// <summary>Gets the widget title.</summary>
    public string Title => Descriptor.Title;

    /// <summary>Gets a value indicating whether <see cref="DetailText"/> is non-empty.</summary>
    public bool HasDetail => !string.IsNullOrWhiteSpace(DetailText);

    /// <summary>Gets a value indicating whether the widget can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether the widget can move down.</summary>
    public bool CanMoveDown { get; }

    /// <summary>Gets a value indicating whether the visual size picker should be shown (hidden for single-size widgets).</summary>
    public bool ShowSizePicker { get; }

    /// <summary>Gets a value indicating whether half-width size is offered for this widget.</summary>
    public bool SupportsSmall { get; }

    /// <summary>Gets a value indicating whether full-width standard size is offered for this widget.</summary>
    public bool SupportsWide { get; }

    /// <summary>Gets a value indicating whether full-width tall size is offered for this widget.</summary>
    public bool SupportsLarge { get; }

    /// <summary>Gets a value indicating whether half-width size is currently selected.</summary>
    public bool IsSmallSelected { get; }

    /// <summary>Gets a value indicating whether full-width standard size is currently selected.</summary>
    public bool IsWideSelected { get; }

    /// <summary>Gets a value indicating whether full-width tall size is currently selected.</summary>
    public bool IsLargeSelected { get; }

    /// <summary>Gets a value indicating whether the widget exposes caregiver settings.</summary>
    public bool IsConfigurable { get; }

    /// <summary>Gets the settings gear button accessible description.</summary>
    public string ConfigureDescription => $"{Title}: {AppResources.HomeWidgetSettingsConfigureButton}";

    /// <summary>Gets the half-width size button accessible description.</summary>
    public string SelectSmallDescription => FormatSizeDescription(Title, HomeWidgetSize.Small, IsSmallSelected);

    /// <summary>Gets the full-width size button accessible description.</summary>
    public string SelectWideDescription => FormatSizeDescription(Title, HomeWidgetSize.Wide, IsWideSelected);

    /// <summary>Gets the tall full-width size button accessible description.</summary>
    public string SelectLargeDescription => FormatSizeDescription(Title, HomeWidgetSize.Large, IsLargeSelected);

    /// <summary>Gets the move-up accessible description.</summary>
    public string MoveUpDescription => $"{Title}: {AppResources.HomeWidgetContactsMoveUp}";

    /// <summary>Gets the move-down accessible description.</summary>
    public string MoveDownDescription => $"{Title}: {AppResources.HomeWidgetContactsMoveDown}";

    /// <summary>Gets the remove accessible description.</summary>
    public string RemoveDescription => $"{Title}: {AppResources.HomeWidgetSettingsRemoveButton}";

    /// <summary>Gets the command moving this widget one position up.</summary>
    public IAsyncRelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command moving this widget one position down.</summary>
    public IAsyncRelayCommand MoveDownCommand { get; }

    /// <summary>Gets the command selecting <see cref="HomeWidgetSize.Small"/>.</summary>
    public IAsyncRelayCommand SelectSmallCommand { get; }

    /// <summary>Gets the command selecting <see cref="HomeWidgetSize.Wide"/>.</summary>
    public IAsyncRelayCommand SelectWideCommand { get; }

    /// <summary>Gets the command selecting <see cref="HomeWidgetSize.Large"/>.</summary>
    public IAsyncRelayCommand SelectLargeCommand { get; }

    /// <summary>Gets the command opening instance configuration.</summary>
    public IAsyncRelayCommand ConfigureCommand { get; }

    /// <summary>Gets the command removing this widget instance.</summary>
    public IAsyncRelayCommand RemoveCommand { get; }

    /// <summary>Resolves <paramref name="storedSize"/> to a size supported by <paramref name="descriptor"/>.</summary>
    public static HomeWidgetSize ResolveEffectiveSize(HomeWidgetSize storedSize, HomeWidgetDescriptor descriptor) =>
        descriptor.AllowedSizes.Contains(storedSize) ? storedSize : descriptor.DefaultSize;

    /// <summary>Formats a <see cref="HomeWidgetSize"/> as a localized German label.</summary>
    public static string FormatSize(HomeWidgetSize size) => size switch
    {
        HomeWidgetSize.Small => AppResources.HomeWidgetSizeSmall,
        HomeWidgetSize.Large => AppResources.HomeWidgetSizeLarge,
        _ => AppResources.HomeWidgetSizeWide
    };

    private static string FormatSizeDescription(string title, HomeWidgetSize size, bool selected)
    {
        var format = selected
            ? AppResources.HomeWidgetSettingsSizeSelectedFormat
            : AppResources.HomeWidgetSettingsSizeFormat;
        return string.Format(CultureInfo.CurrentCulture, format, title, FormatSize(size));
    }

    partial void OnIsVisibleChanged(bool value)
    {
        if (!_suppressVisibilityCallback)
        {
            _ = _onVisibilityChanged(this, value);
        }
    }

    private static string BuildDetail(HomeWidgetInstance instance, HomeWidgetDescriptor descriptor)
    {
        if (instance.TypeKey == HomeWidgetTypes.IconApp)
        {
            var cfg = HomeWidgetConfigSerializer.Deserialize<IconWidgetConfig>(instance.ConfigJson);
            return HomeWidgetIconCatalog.FindOrDefault(cfg.TargetAppKey).Label;
        }

        if (instance.TypeKey == HomeWidgetTypes.ShortcutsAppIcons)
        {
            var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(instance.ConfigJson);
            var countText = cfg.Items.Count == 1
                ? AppResources.HomeWidgetShortcutsUrlCountOne
                : string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetShortcutsUrlCountFormat, cfg.Items.Count);
            return string.IsNullOrWhiteSpace(cfg.SectionTitle)
                ? countText
                : $"{cfg.SectionTitle.Trim()} · {countText}";
        }

        if (instance.TypeKey == HomeWidgetTypes.ContactsFavorites)
        {
            var cfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(instance.ConfigJson);
            return cfg.ManualOrder
                ? AppResources.HomeWidgetContactsSortManualHint
                : AppResources.HomeWidgetContactsSortAutomaticHint;
        }

        if (instance.TypeKey == HomeWidgetTypes.GamesLaunch)
        {
            var cfg = HomeWidgetConfigSerializer.Deserialize<GameLaunchWidgetConfig>(instance.ConfigJson);
            var game = GamesLaunchWidgetProvider.Games.FirstOrDefault(g => string.Equals(g.Key, cfg.GameKey, StringComparison.OrdinalIgnoreCase));
            return string.IsNullOrEmpty(game.Key) ? AppResources.HomeWidgetSettingsRandomGame : game.Label;
        }

        return descriptor.Description;
    }
}

/// <summary>
/// One entry in the "Widget hinzufügen" catalog sheet (issue #149).
/// </summary>
public sealed class HomeWidgetCatalogItemViewModel
{
    /// <summary>Initializes a new instance of the <see cref="HomeWidgetCatalogItemViewModel"/> class.</summary>
    public HomeWidgetCatalogItemViewModel(
        HomeWidgetDescriptor descriptor,
        bool isAlreadyAdded,
        Func<HomeWidgetDescriptor, Task> onAdd)
    {
        Descriptor = descriptor;
        IsAlreadyAdded = isAlreadyAdded;
        CanAdd = !isAlreadyAdded || descriptor.AllowMultiple;
        AddCommand = new AsyncRelayCommand(() => onAdd(descriptor), () => CanAdd);
    }

    /// <summary>Gets the descriptor.</summary>
    public HomeWidgetDescriptor Descriptor { get; }

    /// <summary>Gets the icon glyph.</summary>
    public string Glyph => Descriptor.Glyph;

    /// <summary>Gets the title.</summary>
    public string Title => Descriptor.Title;

    /// <summary>Gets the description.</summary>
    public string Description => Descriptor.Description;

    /// <summary>Gets a value indicating whether a single-instance widget is already on the start page.</summary>
    public bool IsAlreadyAdded { get; }

    /// <summary>Gets a value indicating whether this widget can be added.</summary>
    public bool CanAdd { get; }

    /// <summary>Gets the status badge shown when <see cref="CanAdd"/> is <c>false</c>.</summary>
    public string StatusText => CanAdd ? string.Empty : AppResources.HomeWidgetSettingsAlreadyAdded;

    /// <summary>Gets the add command.</summary>
    public IAsyncRelayCommand AddCommand { get; }
}

/// <summary>
/// One category group in the "Widget hinzufügen" catalog sheet (issue #149).
/// </summary>
public sealed class HomeWidgetCatalogGroupViewModel
{
    /// <summary>Initializes a new instance of the <see cref="HomeWidgetCatalogGroupViewModel"/> class.</summary>
    public HomeWidgetCatalogGroupViewModel(string title, IReadOnlyList<HomeWidgetCatalogItemViewModel> items)
    {
        Title = title;
        Items = items;
    }

    /// <summary>Gets the localized category heading.</summary>
    public string Title { get; }

    /// <summary>Gets the widgets in this category.</summary>
    public IReadOnlyList<HomeWidgetCatalogItemViewModel> Items { get; }
}

/// <summary>
/// One favorite contact row in the caregiver manual sorting list (issue #96).
/// </summary>
public sealed class SortableFavoriteContactViewModel
{
    /// <summary>Initializes a new instance of the <see cref="SortableFavoriteContactViewModel"/> class.</summary>
    public SortableFavoriteContactViewModel(
        Guid contactId,
        string displayName,
        int index,
        int count,
        Func<Guid, int, Task> onMove)
    {
        ContactId = contactId;
        DisplayName = displayName;
        PositionText = (index + 1).ToString(CultureInfo.CurrentCulture);
        CanMoveUp = index > 0;
        CanMoveDown = index < count - 1;
        MoveUpCommand = new AsyncRelayCommand(() => onMove(contactId, -1), () => CanMoveUp);
        MoveDownCommand = new AsyncRelayCommand(() => onMove(contactId, +1), () => CanMoveDown);
    }

    /// <summary>Gets the contact identifier.</summary>
    public Guid ContactId { get; }

    /// <summary>Gets the display name.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the 1-based position text.</summary>
    public string PositionText { get; }

    /// <summary>Gets a value indicating whether the contact can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether the contact can move down.</summary>
    public bool CanMoveDown { get; }

    /// <summary>Gets the move-up description.</summary>
    public string MoveUpDescription => $"{DisplayName}: {AppResources.HomeWidgetContactsMoveUp}";

    /// <summary>Gets the move-down description.</summary>
    public string MoveDownDescription => $"{DisplayName}: {AppResources.HomeWidgetContactsMoveDown}";

    /// <summary>Gets the command moving this contact one position up.</summary>
    public IAsyncRelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command moving this contact one position down.</summary>
    public IAsyncRelayCommand MoveDownCommand { get; }
}

/// <summary>
/// One selectable option in a widget config picker (icon target, list, gallery, game).
/// </summary>
public sealed class HomeWidgetPickerChoiceViewModel
{
    /// <summary>Initializes a new instance of the <see cref="HomeWidgetPickerChoiceViewModel"/> class.</summary>
    public HomeWidgetPickerChoiceViewModel(string key, string label, string glyph, bool isSelected, Func<string, Task> onSelect)
    {
        Key = key;
        Label = label;
        Glyph = glyph;
        IsSelected = isSelected;
        SelectCommand = new AsyncRelayCommand(() => onSelect(key));
    }

    /// <summary>Gets the choice key.</summary>
    public string Key { get; }

    /// <summary>Gets the localized display label.</summary>
    public string Label { get; }

    /// <summary>Gets the icon glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets a value indicating whether this choice is currently active.</summary>
    public bool IsSelected { get; }

    /// <summary>Gets the selection command.</summary>
    public IAsyncRelayCommand SelectCommand { get; }
}

/// <summary>
/// Caregiver editor for configuring start-page widgets, kiosk icon widgets and manual contact sorting (issues #149, #96).
/// </summary>
public sealed partial class HomeWidgetEditorViewModel : ObservableObject
{
    private readonly IHomeWidgetLayoutRepository _repository;
    private readonly IHomeWidgetMigrationService _migration;
    private readonly IHomeWidgetCatalog _catalog;
    private readonly IDashboardSectionOrderService _sectionOrder;
    private readonly IDashboardWidgetSettingsService _legacySettings;
    private readonly ISettingsService _appSettings;
    private readonly ICapabilityProfileStore _capabilityStore;
    private readonly IContactService _contacts;
    private readonly IContactFavoritesService _favorites;
    private readonly IListRepository _lists;
    private readonly IPhotoGalleryRepository _galleries;
    private readonly IDialogService _dialogs;
    private readonly ILogger<HomeWidgetEditorViewModel> _logger;
    private readonly IShortcutIconService? _shortcutIcons;
    private readonly IPhotoPicker? _photoPicker;

    private List<HomeWidgetInstance> _instances = new();
    private HomeWidgetInstance? _configuringInstance;

    [ObservableProperty]
    private bool isCatalogOpen;

    [ObservableProperty]
    private bool isConfigOpen;

    [ObservableProperty]
    private string configSheetTitle = string.Empty;

    [ObservableProperty]
    private bool isConfiguringContacts;

    [ObservableProperty]
    private bool isContactsManualOrder;

    [ObservableProperty]
    private string contactsSortHint = AppResources.HomeWidgetContactsSortAutomaticHint;

    [ObservableProperty]
    private bool isConfiguringPicker;

    [ObservableProperty]
    private string pickerPrompt = string.Empty;

    [ObservableProperty]
    private bool isConfiguringItemCount;

    [ObservableProperty]
    private int configuredItemCount = 3;

    /// <summary>Initializes a new instance of the <see cref="HomeWidgetEditorViewModel"/> class.</summary>
    public HomeWidgetEditorViewModel(
        IHomeWidgetLayoutRepository repository,
        IHomeWidgetMigrationService migration,
        IHomeWidgetCatalog catalog,
        IDashboardSectionOrderService sectionOrder,
        IDashboardWidgetSettingsService legacySettings,
        ISettingsService appSettings,
        ICapabilityProfileStore capabilityStore,
        IContactService contacts,
        IContactFavoritesService favorites,
        IListRepository lists,
        IPhotoGalleryRepository galleries,
        IDialogService dialogs,
        ILogger<HomeWidgetEditorViewModel> logger,
        IShortcutIconService? shortcutIcons = null,
        IPhotoPicker? photoPicker = null)
    {
        _repository = repository;
        _migration = migration;
        _catalog = catalog;
        _sectionOrder = sectionOrder;
        _legacySettings = legacySettings;
        _appSettings = appSettings;
        _capabilityStore = capabilityStore;
        _contacts = contacts;
        _favorites = favorites;
        _lists = lists;
        _galleries = galleries;
        _dialogs = dialogs;
        _logger = logger;
        _shortcutIcons = shortcutIcons;
        _photoPicker = photoPicker;
    }

    /// <summary>Gets the sticky live preview rows of the active start-page layout.</summary>
    public ObservableCollection<HomeWidgetPreviewRow> PreviewRows { get; } = new();

    /// <summary>Gets the active widget instances in caregiver-configured order.</summary>
    public ObservableCollection<HomeWidgetEditorItemViewModel> Widgets { get; } = new();

    /// <summary>Gets the grouped widget catalog shown in the "Widget hinzufügen" sheet.</summary>
    public ObservableCollection<HomeWidgetCatalogGroupViewModel> CatalogGroups { get; } = new();

    /// <summary>Gets the ordered favorite contacts shown when configuring the Favorites widget (#96).</summary>
    public ObservableCollection<SortableFavoriteContactViewModel> SortableContacts { get; } = new();

    /// <summary>Gets the choices shown when configuring an icon target, list, gallery or game widget.</summary>
    public ObservableCollection<HomeWidgetPickerChoiceViewModel> PickerChoices { get; } = new();

    /// <summary>Loads the current layout from SQLite (running migration if needed) and refreshes the preview.</summary>
    [RelayCommand]
    public async Task LoadAsync()
    {
        try
        {
            await _migration.EnsureMigratedAsync();
            _instances = (await _repository.GetAllAsync()).ToList();
            RebuildEditorItems();
            RebuildPreview();
            RebuildCatalog();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Loading start-page widget editor failed");
        }
    }

    /// <summary>Opens the grouped "Widget hinzufügen" catalog sheet.</summary>
    [RelayCommand]
    private void OpenCatalog()
    {
        RebuildCatalog();
        IsCatalogOpen = true;
    }

    /// <summary>Closes the catalog sheet.</summary>
    [RelayCommand]
    private void CloseCatalog() => IsCatalogOpen = false;

    /// <summary>Closes the widget configuration sheet.</summary>
    [RelayCommand]
    private void CloseConfig()
    {
        IsEditingUrlShortcut = false;
        IsConfiguringShortcuts = false;
        IsConfigOpen = false;
        _configuringInstance = null;
    }

    /// <summary>Resets the start page to the default layout of the current capability profile after confirmation.</summary>
    [RelayCommand]
    private async Task ResetToDefaultAsync()
    {
        var confirmed = await _dialogs.ConfirmAsync(
            AppResources.HomeWidgetResetDefaultTitle,
            AppResources.HomeWidgetResetDefaultMessage,
            AppResources.HomeWidgetResetDefaultConfirm,
            AppResources.HomeWidgetResetDefaultCancel);
        if (!confirmed)
        {
            return;
        }

        _instances = HomeWidgetDefaultLayouts.CreateForProfile(_capabilityStore.Current).ToList();
        await PersistAndRefreshAsync();
    }

    /// <summary>Resets favorite contacts back to automatic sorting (heart, star, last call, name) (issue #96).</summary>
    [RelayCommand]
    private async Task ResetContactOrderAsync()
    {
        if (_configuringInstance is null || _configuringInstance.TypeKey != HomeWidgetTypes.ContactsFavorites)
        {
            return;
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(_configuringInstance.ConfigJson);
        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg with
        {
            ManualOrder = false,
            OrderedContactIds = new List<Guid>()
        });

        await PersistAndRefreshAsync();
        await PopulateSortableContactsAsync(_configuringInstance);
    }

    /// <summary>Decreases the item count of the currently configured widget (minimum 1).</summary>
    [RelayCommand]
    private Task DecreaseItemCountAsync() => SetItemCountAsync(Math.Max(1, ConfiguredItemCount - 1));

    /// <summary>Increases the item count of the currently configured widget (maximum 5).</summary>
    [RelayCommand]
    private Task IncreaseItemCountAsync() => SetItemCountAsync(Math.Min(5, ConfiguredItemCount + 1));

    private async Task SetItemCountAsync(int next)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        ConfiguredItemCount = next;
        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(new ItemCountWidgetConfig { MaxItems = next });
        await PersistAndRefreshAsync();
    }

    private async Task AddWidgetAsync(HomeWidgetDescriptor descriptor)
    {
        var instance = new HomeWidgetInstance
        {
            Id = Guid.NewGuid(),
            TypeKey = descriptor.TypeKey,
            Position = _instances.Count,
            Size = descriptor.DefaultSize,
            IsVisible = true,
            ConfigJson = descriptor.TypeKey switch
            {
                HomeWidgetTypes.IconApp => HomeWidgetConfigSerializer.Serialize(new IconWidgetConfig { TargetAppKey = "phone" }),
                HomeWidgetTypes.ShortcutsAppIcons => HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig()),
                _ => "{}"
            }
        };

        _instances.Add(instance);
        IsCatalogOpen = false;
        await PersistAndRefreshAsync();

        if (descriptor.IsConfigurable)
        {
            await OpenConfigForInstanceAsync(instance);
        }
    }

    private async Task MoveWidgetAsync(HomeWidgetEditorItemViewModel item, int offset)
    {
        var idx = _instances.FindIndex(w => w.Id == item.Instance.Id);
        if (idx < 0)
        {
            return;
        }

        var target = Math.Clamp(idx + offset, 0, _instances.Count - 1);
        if (target == idx)
        {
            return;
        }

        var moved = _instances[idx];
        _instances.RemoveAt(idx);
        _instances.Insert(target, moved);
        await PersistAndRefreshAsync();
    }

    private async Task SelectSizeAsync(HomeWidgetEditorItemViewModel item, HomeWidgetSize size)
    {
        if (!item.Descriptor.AllowedSizes.Contains(size) || item.Instance.Size == size)
        {
            return;
        }

        item.Instance.Size = size;
        await PersistAndRefreshAsync();
    }

    private async Task ToggleVisibilityAsync(HomeWidgetEditorItemViewModel item, bool visible)
    {
        item.Instance.IsVisible = visible;
        await PersistAndRefreshAsync();
    }

    private async Task RemoveWidgetAsync(HomeWidgetEditorItemViewModel item)
    {
        _instances.RemoveAll(w => w.Id == item.Instance.Id);
        await PersistAndRefreshAsync();
    }

    private Task OpenConfigAsync(HomeWidgetEditorItemViewModel item) =>
        OpenConfigForInstanceAsync(item.Instance);

    private async Task OpenConfigForInstanceAsync(HomeWidgetInstance instance)
    {
        _configuringInstance = instance;
        var descriptor = _catalog.FindProvider(instance.TypeKey)?.Descriptor;
        ConfigSheetTitle = descriptor?.Title ?? AppResources.HomeWidgetSettingsConfigTitle;

        IsConfiguringContacts = false;
        IsConfiguringPicker = false;
        IsConfiguringItemCount = false;
        IsConfiguringShortcuts = false;
        IsEditingUrlShortcut = false;
        SortableContacts.Clear();
        PickerChoices.Clear();

        switch (instance.TypeKey)
        {
            case HomeWidgetTypes.ContactsFavorites:
                IsConfiguringContacts = true;
                await PopulateSortableContactsAsync(instance);
                break;

            case HomeWidgetTypes.ShortcutsAppIcons:
                PopulateShortcutEditor(instance);
                break;

            case HomeWidgetTypes.IconApp:
                IsConfiguringPicker = true;
                PickerPrompt = AppResources.HomeWidgetSettingsSelectAppLabel;
                var iconCfg = HomeWidgetConfigSerializer.Deserialize<IconWidgetConfig>(instance.ConfigJson);
                foreach (var target in HomeWidgetIconCatalog.All)
                {
                    PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                        target.Key,
                        target.Label,
                        target.Glyph,
                        string.Equals(target.Key, iconCfg.TargetAppKey, StringComparison.OrdinalIgnoreCase),
                        SelectIconTargetAsync));
                }

                break;

            case HomeWidgetTypes.ListsSingle:
                IsConfiguringPicker = true;
                PickerPrompt = AppResources.HomeWidgetSettingsSelectListLabel;
                var listCfg = HomeWidgetConfigSerializer.Deserialize<SingleListWidgetConfig>(instance.ConfigJson);
                PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                    string.Empty,
                    AppResources.HomeWidgetSettingsFirstOpenList,
                    Icons.Lists,
                    !listCfg.ListId.HasValue,
                    SelectListAsync));
                foreach (var list in await _lists.GetListsAsync(isActive: true))
                {
                    PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                        list.Id.ToString("D"),
                        list.Title,
                        Icons.Lists,
                        listCfg.ListId == list.Id,
                        SelectListAsync));
                }

                break;

            case HomeWidgetTypes.GalleriesSingle:
                IsConfiguringPicker = true;
                PickerPrompt = AppResources.HomeWidgetSettingsSelectGalleryLabel;
                var galCfg = HomeWidgetConfigSerializer.Deserialize<SingleGalleryWidgetConfig>(instance.ConfigJson);
                PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                    string.Empty,
                    AppResources.HomeWidgetSettingsFirstGallery,
                    Icons.PhotoLibrary,
                    !galCfg.GalleryId.HasValue,
                    SelectGalleryAsync));
                foreach (var gallery in await _galleries.GetGalleriesAsync())
                {
                    PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                        gallery.Id.ToString("D"),
                        gallery.Title,
                        Icons.PhotoLibrary,
                        galCfg.GalleryId == gallery.Id,
                        SelectGalleryAsync));
                }

                break;

            case HomeWidgetTypes.GamesLaunch:
                IsConfiguringPicker = true;
                PickerPrompt = AppResources.HomeWidgetSettingsSelectGameLabel;
                var gameCfg = HomeWidgetConfigSerializer.Deserialize<GameLaunchWidgetConfig>(instance.ConfigJson);
                PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                    string.Empty,
                    AppResources.HomeWidgetSettingsRandomGame,
                    Icons.Games,
                    string.IsNullOrWhiteSpace(gameCfg.GameKey),
                    SelectGameAsync));
                foreach (var game in GamesLaunchWidgetProvider.Games)
                {
                    PickerChoices.Add(new HomeWidgetPickerChoiceViewModel(
                        game.Key,
                        game.Label,
                        Icons.PlayCircle,
                        string.Equals(game.Key, gameCfg.GameKey, StringComparison.OrdinalIgnoreCase),
                        SelectGameAsync));
                }

                break;

            case HomeWidgetTypes.PhoneRecentCalls:
            case HomeWidgetTypes.DiaryRecent:
            case HomeWidgetTypes.NewsHeadlines:
                IsConfiguringItemCount = true;
                var countCfg = HomeWidgetConfigSerializer.Deserialize<ItemCountWidgetConfig>(instance.ConfigJson);
                ConfiguredItemCount = Math.Clamp(countCfg.MaxItems, 1, 5);
                break;

            default:
                return;
        }

        IsConfigOpen = true;
    }

    private async Task PopulateSortableContactsAsync(HomeWidgetInstance instance)
    {
        await _favorites.EnsureMigratedAsync();
        var allContacts = await _contacts.GetContactsAsync();
        var cfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(instance.ConfigJson);
        var manual = cfg.ManualOrder && cfg.OrderedContactIds.Count > 0 ? cfg.OrderedContactIds : null;
        var ordered = StartPageContacts.SelectFavorites(allContacts, _favorites.FavoriteIds, manual).ToList();

        IsContactsManualOrder = cfg.ManualOrder;
        ContactsSortHint = cfg.ManualOrder
            ? AppResources.HomeWidgetContactsSortManualHint
            : AppResources.HomeWidgetContactsSortAutomaticHint;

        SortableContacts.Clear();
        for (var i = 0; i < ordered.Count; i++)
        {
            SortableContacts.Add(new SortableFavoriteContactViewModel(
                ordered[i].Id,
                ordered[i].DisplayName,
                i,
                ordered.Count,
                MoveContactAsync));
        }
    }

    private async Task MoveContactAsync(Guid contactId, int offset)
    {
        if (_configuringInstance is null || _configuringInstance.TypeKey != HomeWidgetTypes.ContactsFavorites)
        {
            return;
        }

        var currentOrder = SortableContacts.Select(c => c.ContactId).ToList();
        var updatedOrder = StartPageContacts.MoveInOrder(currentOrder, contactId, offset).ToList();
        var cfg = HomeWidgetConfigSerializer.Deserialize<FavoritesWidgetConfig>(_configuringInstance.ConfigJson);
        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg with
        {
            ManualOrder = true,
            OrderedContactIds = updatedOrder
        });

        await PersistAndRefreshAsync();
        await PopulateSortableContactsAsync(_configuringInstance);
    }

    private async Task SelectIconTargetAsync(string key)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(new IconWidgetConfig { TargetAppKey = key });
        await PersistAndRefreshAsync();
        IsConfigOpen = false;
    }

    private async Task SelectListAsync(string key)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        var listId = Guid.TryParse(key, out var parsed) ? parsed : (Guid?)null;
        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(new SingleListWidgetConfig { ListId = listId });
        await PersistAndRefreshAsync();
        IsConfigOpen = false;
    }

    private async Task SelectGalleryAsync(string key)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        var galId = Guid.TryParse(key, out var parsed) ? parsed : (Guid?)null;
        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(new SingleGalleryWidgetConfig { GalleryId = galId });
        await PersistAndRefreshAsync();
        IsConfigOpen = false;
    }

    private async Task SelectGameAsync(string key)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(new GameLaunchWidgetConfig { GameKey = string.IsNullOrWhiteSpace(key) ? null : key });
        await PersistAndRefreshAsync();
        IsConfigOpen = false;
    }

    private async Task PersistAndRefreshAsync()
    {
        await _repository.ReplaceAllAsync(_instances);
        SyncLegacyPreferences(_instances);
        RebuildEditorItems();
        RebuildPreview();
        RebuildCatalog();
    }

    /// <summary>
    /// Keeps legacy Preferences (<see cref="IDashboardSectionOrderService"/> and <see cref="IDashboardWidgetSettingsService"/>)
    /// synchronized with the SQLite widget layout so classic sections reflect every caregiver change immediately.
    /// </summary>
    public void SyncLegacyPreferences(IReadOnlyList<HomeWidgetInstance> instances)
    {
        var classicOrder = new List<DashboardSection>();
        foreach (var w in instances)
        {
            var mapped = w.TypeKey switch
            {
                HomeWidgetTypes.ContactsFavorites => (DashboardSection?)DashboardSection.Contacts,
                HomeWidgetTypes.PlacesMyPlaces => DashboardSection.Places,
                HomeWidgetTypes.ListsOpen => DashboardSection.Lists,
                HomeWidgetTypes.AppointmentsUpcoming => DashboardSection.Appointments,
                HomeWidgetTypes.GalleriesRotatingPhotos => DashboardSection.GalleryPhotos,
                HomeWidgetTypes.AppsQuickLaunch => DashboardSection.Apps,
                _ => null
            };
            if (mapped.HasValue && !classicOrder.Contains(mapped.Value))
            {
                classicOrder.Add(mapped.Value);
            }
        }

        _sectionOrder.Save(classicOrder);

        var showAppointments = instances.Any(w => w.TypeKey == HomeWidgetTypes.AppointmentsUpcoming && w.IsVisible);
        var showLists = instances.Any(w => w.TypeKey == HomeWidgetTypes.ListsOpen && w.IsVisible);
        var showPlaces = instances.Any(w => w.TypeKey == HomeWidgetTypes.PlacesMyPlaces && w.IsVisible);
        var showGallery = instances.Any(w => w.TypeKey == HomeWidgetTypes.GalleriesRotatingPhotos && w.IsVisible);

        _legacySettings.Save(_legacySettings.Current with
        {
            ShowAppointmentsWidget = showAppointments,
            ShowListsSection = showLists,
            ShowPlacesSection = showPlaces,
            ShowGalleryWidget = showGallery
        });
    }

    private void RebuildEditorItems()
    {
        Widgets.Clear();
        var visibleKnown = _instances
            .Select(w => (Instance: w, Descriptor: _catalog.FindProvider(w.TypeKey)?.Descriptor))
            .Where(x => x.Descriptor is not null)
            .ToList();

        for (var i = 0; i < visibleKnown.Count; i++)
        {
            var (inst, desc) = visibleKnown[i];
            Widgets.Add(new HomeWidgetEditorItemViewModel(
                inst,
                desc!,
                i,
                visibleKnown.Count,
                MoveWidgetAsync,
                SelectSizeAsync,
                ToggleVisibilityAsync,
                OpenConfigAsync,
                RemoveWidgetAsync));
        }
    }

    private void RebuildPreview()
    {
        PreviewRows.Clear();
        var visible = _instances
            .Where(w => w.IsVisible)
            .Select(w => (Instance: w, Descriptor: _catalog.FindProvider(w.TypeKey)?.Descriptor))
            .Where(x => x.Descriptor is not null)
            .ToList();

        var arranged = HomeWidgetRowLayout.Arrange(
            visible,
            x => HomeWidgetEditorItemViewModel.ResolveEffectiveSize(x.Instance.Size, x.Descriptor!),
            _appSettings.Current.TextScale);
        foreach (var row in arranged)
        {
            PreviewRows.Add(new HomeWidgetPreviewRow(
                ToPreviewItem(row.First.Instance, row.First.Descriptor!),
                row.Second.Descriptor is null ? null : ToPreviewItem(row.Second.Instance, row.Second.Descriptor)));
        }
    }

    private static HomeWidgetPreviewItem ToPreviewItem(HomeWidgetInstance instance, HomeWidgetDescriptor descriptor)
    {
        var title = descriptor.Title;
        var glyph = descriptor.Glyph;
        if (instance.TypeKey == HomeWidgetTypes.IconApp)
        {
            var cfg = HomeWidgetConfigSerializer.Deserialize<IconWidgetConfig>(instance.ConfigJson);
            var target = HomeWidgetIconCatalog.FindOrDefault(cfg.TargetAppKey);
            title = target.Label;
            glyph = target.Glyph;
        }

        return new HomeWidgetPreviewItem(
            glyph,
            title,
            HomeWidgetEditorItemViewModel.ResolveEffectiveSize(instance.Size, descriptor));
    }

    private void RebuildCatalog()
    {
        CatalogGroups.Clear();
        var existingTypes = _instances.Select(w => w.TypeKey).ToHashSet(StringComparer.Ordinal);
        var grouped = _catalog.Descriptors
            .GroupBy(d => d.Category)
            .OrderBy(g => g.Key == HomeWidgetCategory.Icons ? -1 : (int)g.Key);

        foreach (var group in grouped)
        {
            var items = group
                .Select(d => new HomeWidgetCatalogItemViewModel(d, existingTypes.Contains(d.TypeKey), AddWidgetAsync))
                .ToList();
            CatalogGroups.Add(new HomeWidgetCatalogGroupViewModel(FormatCategory(group.Key), items));
        }
    }

    private static string FormatCategory(HomeWidgetCategory category) => category switch
    {
        HomeWidgetCategory.ClockAndWeather => AppResources.HomeWidgetCatClockAndWeather,
        HomeWidgetCategory.PhoneAndContacts => AppResources.HomeWidgetCatPhoneAndContacts,
        HomeWidgetCategory.Tasks => AppResources.HomeWidgetCatTasks,
        HomeWidgetCategory.Diary => AppResources.HomeWidgetCatDiary,
        HomeWidgetCategory.Appointments => AppResources.HomeWidgetCatAppointments,
        HomeWidgetCategory.Lists => AppResources.HomeWidgetCatLists,
        HomeWidgetCategory.Places => AppResources.HomeWidgetCatPlaces,
        HomeWidgetCategory.Galleries => AppResources.HomeWidgetCatGalleries,
        HomeWidgetCategory.Games => AppResources.HomeWidgetCatGames,
        HomeWidgetCategory.News => AppResources.HomeWidgetCatNews,
        HomeWidgetCategory.Apps => AppResources.HomeWidgetCatApps,
        HomeWidgetCategory.Icons => AppResources.HomeWidgetCatIcons,
        _ => category.ToString()
    };
}
