using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.HomeWidgets;
using Erinnerfant.Services.Photos;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// Selectable <c>shortcuts.appIcons</c> section option on <c>SaveWebShortcutPage</c> when 2+ sections exist (issue #161).
/// </summary>
public sealed partial class ShortcutSectionChoiceViewModel : ObservableObject
{
    private readonly Action<ShortcutSectionChoiceViewModel> _onSelect;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>Initializes a new instance of the <see cref="ShortcutSectionChoiceViewModel"/> class.</summary>
    public ShortcutSectionChoiceViewModel(
        ShortcutTargetSection section,
        bool isSelected,
        Action<ShortcutSectionChoiceViewModel> onSelect)
    {
        Section = section;
        this.isSelected = isSelected;
        _onSelect = onSelect;
        CountLabel = section.ItemCount == 1
            ? AppResources.HomeWidgetShortcutsUrlCountOne
            : string.Format(AppResources.HomeWidgetShortcutsUrlCountFormat, section.ItemCount);
        SelectCommand = new RelayCommand(() => _onSelect(this));
    }

    /// <summary>Gets the underlying target section metadata.</summary>
    public ShortcutTargetSection Section { get; }

    /// <summary>Gets the section display title.</summary>
    public string DisplayTitle => Section.DisplayTitle;

    /// <summary>Gets the formatted icon count label.</summary>
    public string CountLabel { get; }

    /// <summary>Gets the command selecting this section as the save target.</summary>
    public IRelayCommand SelectCommand { get; }
}

/// <summary>
/// View model for <c>SaveWebShortcutPage</c>: lets the caregiver confirm or edit title, URL, icon/color/photo
/// and target section before saving a shared browser or in-app web link onto the start page (issue #161).
/// </summary>
public sealed partial class SaveWebShortcutViewModel : ObservableObject
{
    private readonly IHomeShortcutSaver _saver;
    private readonly IPendingSharedLinkStore _pendingStore;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly ILogger<SaveWebShortcutViewModel> _logger;
    private readonly IShortcutIconService? _shortcutIcons;
    private readonly IPhotoPicker? _photoPicker;

    private IReadOnlyList<ShortcutTargetSection> _sections = Array.Empty<ShortcutTargetSection>();
    private Guid? _selectedWidgetId;
    private bool _initialized;

    [ObservableProperty]
    private string shortcutTitle = string.Empty;

    [ObservableProperty]
    private string shortcutUrl = string.Empty;

    [ObservableProperty]
    private string? iconPath;

    [ObservableProperty]
    private string selectedGlyph = Icons.Public;

    [ObservableProperty]
    private string selectedAccentHex = ShortcutIconPalette.DefaultAccentHex;

    [ObservableProperty]
    private bool isFetchingFavicon;

    [ObservableProperty]
    private bool isSaving;

    [ObservableProperty]
    private string statusMessage = string.Empty;

    [ObservableProperty]
    private string errorMessage = string.Empty;

    [ObservableProperty]
    private string duplicateWarningMessage = string.Empty;

    [ObservableProperty]
    private string sectionHintMessage = string.Empty;

    [ObservableProperty]
    private bool hasMultipleSections;

    /// <summary>
    /// Initializes a new instance of the <see cref="SaveWebShortcutViewModel"/> class.
    /// </summary>
    public SaveWebShortcutViewModel(
        IHomeShortcutSaver saver,
        IPendingSharedLinkStore pendingStore,
        INavigationService navigation,
        IDialogService dialogs,
        ILogger<SaveWebShortcutViewModel> logger,
        IShortcutIconService? shortcutIcons = null,
        IPhotoPicker? photoPicker = null)
    {
        _saver = saver ?? throw new ArgumentNullException(nameof(saver));
        _pendingStore = pendingStore ?? throw new ArgumentNullException(nameof(pendingStore));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _shortcutIcons = shortcutIcons;
        _photoPicker = photoPicker;

        RebuildPaletteChoices();
    }

    /// <summary>Gets selectable target sections when two or more <c>shortcuts.appIcons</c> widgets exist.</summary>
    public ObservableCollection<ShortcutSectionChoiceViewModel> TargetSections { get; } = new();

    /// <summary>Gets curated Material symbol choices.</summary>
    public ObservableCollection<ShortcutGlyphChoiceViewModel> GlyphChoices { get; } = new();

    /// <summary>Gets high-contrast accent color choices.</summary>
    public ObservableCollection<ShortcutColorChoiceViewModel> ColorChoices { get; } = new();

    /// <summary>Gets a value indicating whether a cached favicon or picked photo is previewed.</summary>
    public bool HasIconImage => !string.IsNullOrWhiteSpace(IconPath);

    /// <summary>Gets a value indicating whether the Material glyph badge is previewed.</summary>
    public bool ShowsGlyphBadge => !HasIconImage;

    /// <summary>Gets a value indicating whether a status hint is displayed.</summary>
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);

    /// <summary>Gets a value indicating whether a validation or save error is displayed.</summary>
    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    /// <summary>Gets a value indicating whether a duplicate-URL notice is displayed.</summary>
    public bool HasDuplicateWarning => !string.IsNullOrWhiteSpace(DuplicateWarningMessage);

    /// <summary>Gets a value indicating whether a section placement hint is displayed.</summary>
    public bool HasSectionHint => !string.IsNullOrWhiteSpace(SectionHintMessage);

    /// <summary>Gets a value indicating whether the photo picker button is available.</summary>
    public bool CanPickPhoto => _photoPicker is not null && _shortcutIcons is not null;

    /// <summary>Gets a value indicating whether the save button is currently enabled.</summary>
    public bool CanSave => !IsSaving;

    partial void OnIconPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasIconImage));
        OnPropertyChanged(nameof(ShowsGlyphBadge));
    }

    partial void OnStatusMessageChanged(string value) => OnPropertyChanged(nameof(HasStatusMessage));

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(HasErrorMessage));

    partial void OnDuplicateWarningMessageChanged(string value) => OnPropertyChanged(nameof(HasDuplicateWarning));

    partial void OnSectionHintMessageChanged(string value) => OnPropertyChanged(nameof(HasSectionHint));

    partial void OnIsSavingChanged(bool value) => OnPropertyChanged(nameof(CanSave));

    /// <summary>
    /// Loads the waiting link draft from <see cref="IPendingSharedLinkStore"/>, resolves target sections,
    /// and starts an automatic favicon lookup.
    /// </summary>
    public async Task InitializeAsync(CancellationToken ct = default)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;

        Uri? draftUrl = null;
        if (_pendingStore.TryTakeDraft(out var draft) && draft is not null)
        {
            draftUrl = draft.Url;
            ShortcutUrl = draft.Url.AbsoluteUri;
            ShortcutTitle = string.IsNullOrWhiteSpace(draft.SuggestedTitle)
                ? SharedLinkParser.CleanHostName(draft.Url)
                : draft.SuggestedTitle;
        }

        await LoadTargetSectionsAsync(draftUrl, ct);

        if (draftUrl is not null)
        {
            await FetchFaviconAsync();
        }
    }

    /// <summary>Attempts to fetch and locally cache the website's favicon or Apple Touch Icon.</summary>
    [RelayCommand]
    private async Task FetchFaviconAsync()
    {
        ErrorMessage = string.Empty;
        StatusMessage = string.Empty;

        if (!ShortcutUrlValidator.TryNormalize(ShortcutUrl, out var uri) || uri is null)
        {
            ErrorMessage = AppResources.HomeWidgetShortcutsUrlInvalid;
            return;
        }

        ShortcutUrl = uri.AbsoluteUri;

        if (_shortcutIcons is null)
        {
            StatusMessage = AppResources.HomeWidgetShortcutsUrlIconNotFound;
            return;
        }

        IsFetchingFavicon = true;
        StatusMessage = AppResources.HomeWidgetShortcutsUrlFetchingIcon;
        try
        {
            var cachedPath = await _shortcutIcons.FetchAndCacheFaviconAsync(uri);
            if (!string.IsNullOrWhiteSpace(cachedPath))
            {
                IconPath = cachedPath;
                StatusMessage = AppResources.HomeWidgetShortcutsUrlIconLoaded;
            }
            else
            {
                StatusMessage = AppResources.HomeWidgetShortcutsUrlIconNotFound;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fetching favicon for {Url} failed", uri);
            StatusMessage = AppResources.HomeWidgetShortcutsUrlIconNotFound;
        }
        finally
        {
            IsFetchingFavicon = false;
        }
    }

    /// <summary>Opens the device photo picker to choose a custom image for the shortcut.</summary>
    [RelayCommand]
    private async Task PickPhotoAsync()
    {
        if (_photoPicker is null || _shortcutIcons is null)
        {
            return;
        }

        ErrorMessage = string.Empty;
        try
        {
            var picked = await _photoPicker.PickAsync();
            if (picked.Count == 0)
            {
                return;
            }

            await using var stream = await picked[0].OpenAsync(CancellationToken.None);
            var stored = await _shortcutIcons.ImportPhotoStreamAsync(stream, picked[0].FileName);
            if (!string.IsNullOrWhiteSpace(stored))
            {
                IconPath = stored;
                StatusMessage = string.Empty;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Picking custom photo for shared web shortcut failed");
        }
    }

    /// <summary>Clears any cached favicon or custom photo so the Material symbol badge is shown.</summary>
    [RelayCommand]
    private void ClearPhoto()
    {
        IconPath = null;
        StatusMessage = string.Empty;
    }

    /// <summary>Validates input and saves the shortcut onto the start page.</summary>
    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsSaving)
        {
            return;
        }

        ErrorMessage = string.Empty;

        var title = (ShortcutTitle ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            ErrorMessage = AppResources.HomeWidgetShortcutsUrlNameRequired;
            return;
        }

        if (!ShortcutUrlValidator.TryNormalize(ShortcutUrl, out var uri) || uri is null)
        {
            ErrorMessage = AppResources.HomeWidgetShortcutsUrlInvalid;
            return;
        }

        IsSaving = true;
        try
        {
            var result = await _saver.SaveUrlShortcutAsync(new SaveShortcutRequest(
                Title: title,
                Url: uri,
                IconPath: IconPath,
                Glyph: SelectedGlyph,
                AccentColorHex: SelectedAccentHex,
                TargetWidgetId: _selectedWidgetId));

            var confirmation = result.CreatedNewSection
                ? string.Format(AppResources.SaveWebShortcutSavedCreatedSectionFormat, title, result.SectionTitle)
                : string.Format(AppResources.SaveWebShortcutSavedMessageFormat, title, result.SectionTitle);

            await _dialogs.AlertAsync(AppResources.SaveWebShortcutSavedTitle, confirmation, AppResources.CommonClose);
            await _navigation.GoBackAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Saving shared web shortcut {Url} failed", uri);
            ErrorMessage = AppResources.SaveWebShortcutSaveFailed;
        }
        finally
        {
            IsSaving = false;
        }
    }

    /// <summary>Closes the page without saving.</summary>
    [RelayCommand]
    private Task CancelAsync() => _navigation.GoBackAsync();

    private async Task LoadTargetSectionsAsync(Uri? checkUrl, CancellationToken ct)
    {
        try
        {
            _sections = await _saver.GetTargetSectionsAsync(checkUrl, ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Loading target shortcut sections failed");
            _sections = Array.Empty<ShortcutTargetSection>();
        }

        TargetSections.Clear();

        if (_sections.Count == 0)
        {
            _selectedWidgetId = null;
            HasMultipleSections = false;
            SectionHintMessage = AppResources.SaveWebShortcutAutoCreateHint;
            DuplicateWarningMessage = string.Empty;
            return;
        }

        if (_sections.Count == 1)
        {
            var only = _sections[0];
            _selectedWidgetId = only.WidgetId;
            HasMultipleSections = false;
            SectionHintMessage = string.Format(AppResources.SaveWebShortcutSingleSectionHintFormat, only.DisplayTitle);
            DuplicateWarningMessage = only.ContainsUrl ? AppResources.SaveWebShortcutDuplicateWarning : string.Empty;
            return;
        }

        HasMultipleSections = true;
        SectionHintMessage = string.Empty;
        _selectedWidgetId = _sections[0].WidgetId;

        for (var i = 0; i < _sections.Count; i++)
        {
            var section = _sections[i];
            TargetSections.Add(new ShortcutSectionChoiceViewModel(
                section,
                isSelected: i == 0,
                SelectTargetSection));
        }

        UpdateDuplicateWarningForSelection();
    }

    private void SelectTargetSection(ShortcutSectionChoiceViewModel chosen)
    {
        _selectedWidgetId = chosen.Section.WidgetId;
        foreach (var item in TargetSections)
        {
            item.IsSelected = item.Section.WidgetId == _selectedWidgetId;
        }

        UpdateDuplicateWarningForSelection();
    }

    private void UpdateDuplicateWarningForSelection()
    {
        var selected = _sections.FirstOrDefault(s => s.WidgetId == _selectedWidgetId);
        DuplicateWarningMessage = selected is { ContainsUrl: true }
            ? AppResources.SaveWebShortcutDuplicateWarning
            : string.Empty;
    }

    private void RebuildPaletteChoices()
    {
        GlyphChoices.Clear();
        foreach (var g in ShortcutIconPalette.Glyphs)
        {
            GlyphChoices.Add(new ShortcutGlyphChoiceViewModel(
                g.Key,
                g.Glyph,
                g.Label,
                string.Equals(SelectedGlyph, g.Glyph, StringComparison.Ordinal),
                SelectGlyph));
        }

        ColorChoices.Clear();
        foreach (var c in ShortcutIconPalette.Colors)
        {
            ColorChoices.Add(new ShortcutColorChoiceViewModel(
                c.Hex,
                c.Label,
                string.Equals(SelectedAccentHex, c.Hex, StringComparison.OrdinalIgnoreCase),
                SelectAccentColor));
        }
    }

    private void SelectGlyph(string glyph)
    {
        SelectedGlyph = glyph;
        IconPath = null;
        RebuildPaletteChoices();
    }

    private void SelectAccentColor(string hex)
    {
        SelectedAccentHex = ShortcutIconPalette.NormalizeColorHex(hex);
        RebuildPaletteChoices();
    }
}
