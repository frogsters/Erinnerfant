using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.HomeWidgets;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels.HomeWidgets;

public sealed partial class HomeWidgetEditorViewModel
{
    private Guid? _editingShortcutId;
    private bool _suppressShortcutTitlePersist;

    [ObservableProperty]
    private bool isConfiguringShortcuts;

    [ObservableProperty]
    private string shortcutSectionTitle = string.Empty;

    [ObservableProperty]
    private bool isEditingUrlShortcut;

    [ObservableProperty]
    private string urlEditorHeading = string.Empty;

    [ObservableProperty]
    private string urlShortcutName = string.Empty;

    [ObservableProperty]
    private string urlShortcutAddress = string.Empty;

    [ObservableProperty]
    private string? urlShortcutIconPath;

    [ObservableProperty]
    private string urlShortcutGlyph = Icons.Public;

    [ObservableProperty]
    private string urlShortcutAccentHex = ShortcutIconPalette.DefaultAccentHex;

    [ObservableProperty]
    private bool isFetchingFavicon;

    [ObservableProperty]
    private string urlEditorStatus = string.Empty;

    [ObservableProperty]
    private string urlEditorError = string.Empty;

    /// <summary>Gets the configured shortcuts for the active <c>shortcuts.appIcons</c> widget.</summary>
    public ObservableCollection<ShortcutEditorItemViewModel> ConfiguredShortcuts { get; } = new();

    /// <summary>Gets the internal Erinnerfant areas that can be added as pure app icons.</summary>
    public ObservableCollection<ShortcutAppChoiceViewModel> AvailableInternalApps { get; } = new();

    /// <summary>Gets the curated Material icon choices for URL shortcuts.</summary>
    public ObservableCollection<ShortcutGlyphChoiceViewModel> ShortcutGlyphChoices { get; } = new();

    /// <summary>Gets the curated accent color choices for URL shortcuts.</summary>
    public ObservableCollection<ShortcutColorChoiceViewModel> ShortcutColorChoices { get; } = new();

    /// <summary>Gets a value indicating whether no shortcuts have been added to this section yet.</summary>
    public bool HasNoConfiguredShortcuts => ConfiguredShortcuts.Count == 0;

    /// <summary>Gets a value indicating whether a cached favicon or picked photo is currently previewed.</summary>
    public bool HasUrlShortcutIconImage => !string.IsNullOrWhiteSpace(UrlShortcutIconPath) && File.Exists(UrlShortcutIconPath);

    /// <summary>Gets a value indicating whether the Material glyph badge is currently previewed.</summary>
    public bool ShowsUrlShortcutGlyphBadge => !HasUrlShortcutIconImage;

    /// <summary>Gets a value indicating whether a non-error status hint is displayed in the URL editor.</summary>
    public bool HasUrlEditorStatus => !string.IsNullOrWhiteSpace(UrlEditorStatus);

    /// <summary>Gets a value indicating whether a validation error is displayed in the URL editor.</summary>
    public bool HasUrlEditorError => !string.IsNullOrWhiteSpace(UrlEditorError);

    /// <summary>Gets a value indicating whether the device photo picker is available for shortcut icons.</summary>
    public bool CanPickShortcutPhoto => _photoPicker is not null && _shortcutIcons is not null;

    partial void OnUrlShortcutIconPathChanged(string? value)
    {
        OnPropertyChanged(nameof(HasUrlShortcutIconImage));
        OnPropertyChanged(nameof(ShowsUrlShortcutGlyphBadge));
    }

    partial void OnUrlEditorStatusChanged(string value) => OnPropertyChanged(nameof(HasUrlEditorStatus));

    partial void OnUrlEditorErrorChanged(string value) => OnPropertyChanged(nameof(HasUrlEditorError));

    partial void OnShortcutSectionTitleChanged(string value)
    {
        if (_suppressShortcutTitlePersist || !IsConfiguringShortcuts || _configuringInstance is null)
        {
            return;
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(_configuringInstance.ConfigJson);
        var trimmed = (value ?? string.Empty).Trim();
        if (string.Equals(cfg.SectionTitle, trimmed, StringComparison.Ordinal))
        {
            return;
        }

        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg with { SectionTitle = trimmed });
        _ = PersistAndRefreshAsync();
    }

    private void PopulateShortcutEditor(HomeWidgetInstance instance)
    {
        IsConfiguringShortcuts = true;
        IsEditingUrlShortcut = false;
        _editingShortcutId = null;

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(instance.ConfigJson);
        _suppressShortcutTitlePersist = true;
        ShortcutSectionTitle = cfg.SectionTitle ?? string.Empty;
        _suppressShortcutTitlePersist = false;

        RebuildConfiguredShortcutsList(cfg);

        AvailableInternalApps.Clear();
        foreach (var target in HomeWidgetIconCatalog.All)
        {
            AvailableInternalApps.Add(new ShortcutAppChoiceViewModel(
                target.Key,
                target.Label,
                target.Glyph,
                ShortcutIconPalette.ColorForInternalApp(target.Key),
                AddInternalAppShortcutAsync));
        }
    }

    private void RebuildConfiguredShortcutsList(ShortcutIconsWidgetConfig cfg)
    {
        ConfiguredShortcuts.Clear();
        for (var i = 0; i < cfg.Items.Count; i++)
        {
            var entry = cfg.Items[i];
            string title;
            string subtitle;
            string glyph;
            string color;

            if (entry.Kind == ShortcutIconKind.InternalApp)
            {
                var target = HomeWidgetIconCatalog.FindOrDefault(entry.TargetAppKey);
                title = string.IsNullOrWhiteSpace(entry.Title) ? target.Label : entry.Title.Trim();
                subtitle = AppResources.HomeWidgetShortcutsBadgeInternal;
                glyph = target.Glyph;
                color = string.IsNullOrWhiteSpace(entry.AccentColorHex)
                    ? ShortcutIconPalette.ColorForInternalApp(target.Key)
                    : ShortcutIconPalette.NormalizeColorHex(entry.AccentColorHex);
            }
            else
            {
                title = string.IsNullOrWhiteSpace(entry.Title) ? AppResources.WebShortcutTitleFallback : entry.Title.Trim();
                subtitle = FormatShortUrlSubtitle(entry.Url);
                glyph = string.IsNullOrWhiteSpace(entry.Glyph) ? Icons.Public : entry.Glyph;
                color = ShortcutIconPalette.NormalizeColorHex(entry.AccentColorHex);
            }

            ConfiguredShortcuts.Add(new ShortcutEditorItemViewModel(
                entry.Id,
                entry.Kind,
                title,
                subtitle,
                glyph,
                color,
                entry.IconPath,
                canMoveUp: i > 0,
                canMoveDown: i < cfg.Items.Count - 1,
                onMoveUp: id => MoveShortcutAsync(id, -1),
                onMoveDown: id => MoveShortcutAsync(id, +1),
                onEdit: StartEditUrlShortcut,
                onDelete: DeleteShortcutAsync));
        }

        OnPropertyChanged(nameof(HasNoConfiguredShortcuts));
    }

    private async Task AddInternalAppShortcutAsync(string targetAppKey)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        var target = HomeWidgetIconCatalog.FindOrDefault(targetAppKey);
        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(_configuringInstance.ConfigJson);
        cfg.Items.Add(new ShortcutIconEntry
        {
            Id = Guid.NewGuid(),
            Kind = ShortcutIconKind.InternalApp,
            TargetAppKey = target.Key,
            Title = target.Label,
            Glyph = target.Glyph,
            AccentColorHex = ShortcutIconPalette.ColorForInternalApp(target.Key)
        });

        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg);
        RebuildConfiguredShortcutsList(cfg);
        await PersistAndRefreshAsync();
    }

    /// <summary>Opens the inline form to add a new URL shortcut.</summary>
    [RelayCommand]
    private void StartAddUrlShortcut()
    {
        _editingShortcutId = null;
        UrlEditorHeading = AppResources.HomeWidgetShortcutsNewUrlTitle;
        UrlShortcutName = string.Empty;
        UrlShortcutAddress = string.Empty;
        UrlShortcutIconPath = null;
        UrlShortcutGlyph = Icons.Public;
        UrlShortcutAccentHex = ShortcutIconPalette.DefaultAccentHex;
        UrlEditorStatus = string.Empty;
        UrlEditorError = string.Empty;
        RebuildUrlPaletteChoices();
        IsEditingUrlShortcut = true;
    }

    private void StartEditUrlShortcut(Guid entryId)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(_configuringInstance.ConfigJson);
        var entry = cfg.Items.FirstOrDefault(e => e.Id == entryId && e.Kind == ShortcutIconKind.Url);
        if (entry is null)
        {
            return;
        }

        _editingShortcutId = entry.Id;
        UrlEditorHeading = AppResources.HomeWidgetShortcutsEditUrlTitle;
        UrlShortcutName = entry.Title;
        UrlShortcutAddress = entry.Url ?? string.Empty;
        UrlShortcutIconPath = entry.IconPath;
        UrlShortcutGlyph = string.IsNullOrWhiteSpace(entry.Glyph) ? Icons.Public : entry.Glyph;
        UrlShortcutAccentHex = ShortcutIconPalette.NormalizeColorHex(entry.AccentColorHex);
        UrlEditorStatus = string.Empty;
        UrlEditorError = string.Empty;
        RebuildUrlPaletteChoices();
        IsEditingUrlShortcut = true;
    }

    /// <summary>Cancels the inline URL shortcut editor without saving changes.</summary>
    [RelayCommand]
    private void CancelUrlShortcut()
    {
        IsEditingUrlShortcut = false;
        _editingShortcutId = null;
        UrlEditorError = string.Empty;
        UrlEditorStatus = string.Empty;
    }

    /// <summary>Attempts to fetch and locally cache the website's favicon or Apple Touch Icon.</summary>
    [RelayCommand]
    private async Task FetchUrlFaviconAsync()
    {
        UrlEditorError = string.Empty;
        UrlEditorStatus = string.Empty;

        if (!ShortcutUrlValidator.TryNormalize(UrlShortcutAddress, out var uri) || uri is null)
        {
            UrlEditorError = AppResources.HomeWidgetShortcutsUrlInvalid;
            return;
        }

        UrlShortcutAddress = uri.AbsoluteUri;

        if (_shortcutIcons is null)
        {
            UrlEditorStatus = AppResources.HomeWidgetShortcutsUrlIconNotFound;
            return;
        }

        IsFetchingFavicon = true;
        UrlEditorStatus = AppResources.HomeWidgetShortcutsUrlFetchingIcon;
        try
        {
            var cachedPath = await _shortcutIcons.FetchAndCacheFaviconAsync(uri);
            if (!string.IsNullOrWhiteSpace(cachedPath))
            {
                UrlShortcutIconPath = cachedPath;
                UrlEditorStatus = AppResources.HomeWidgetShortcutsUrlIconLoaded;
            }
            else
            {
                UrlEditorStatus = AppResources.HomeWidgetShortcutsUrlIconNotFound;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Fetching favicon for {Url} failed", uri);
            UrlEditorStatus = AppResources.HomeWidgetShortcutsUrlIconNotFound;
        }
        finally
        {
            IsFetchingFavicon = false;
        }
    }

    /// <summary>Opens the system photo picker to choose a custom image for the URL shortcut.</summary>
    [RelayCommand]
    private async Task PickUrlPhotoAsync()
    {
        if (_photoPicker is null || _shortcutIcons is null)
        {
            return;
        }

        UrlEditorError = string.Empty;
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
                UrlShortcutIconPath = stored;
                UrlEditorStatus = string.Empty;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Picking custom photo for URL shortcut failed");
        }
    }

    /// <summary>Removes the selected favicon or photo so the Material glyph badge is shown instead.</summary>
    [RelayCommand]
    private void ClearUrlPhoto()
    {
        UrlShortcutIconPath = null;
        UrlEditorStatus = string.Empty;
    }

    /// <summary>Validates and saves the new or edited URL shortcut into the widget configuration.</summary>
    [RelayCommand]
    private async Task SaveUrlShortcutAsync()
    {
        if (_configuringInstance is null)
        {
            return;
        }

        UrlEditorError = string.Empty;
        var name = (UrlShortcutName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            UrlEditorError = AppResources.HomeWidgetShortcutsUrlNameRequired;
            return;
        }

        if (!ShortcutUrlValidator.TryNormalize(UrlShortcutAddress, out var uri) || uri is null)
        {
            UrlEditorError = AppResources.HomeWidgetShortcutsUrlInvalid;
            return;
        }

        var iconPath = UrlShortcutIconPath;
        if (string.IsNullOrWhiteSpace(iconPath) && _editingShortcutId is null && _shortcutIcons is not null)
        {
            IsFetchingFavicon = true;
            try
            {
                iconPath = await _shortcutIcons.FetchAndCacheFaviconAsync(uri);
            }
            catch (Exception ex)
            {
                _logger.LogDebug(ex, "Auto-fetching favicon on save failed for {Url}", uri);
            }
            finally
            {
                IsFetchingFavicon = false;
            }
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(_configuringInstance.ConfigJson);
        var entry = new ShortcutIconEntry
        {
            Id = _editingShortcutId ?? Guid.NewGuid(),
            Kind = ShortcutIconKind.Url,
            Title = name,
            Url = uri.AbsoluteUri,
            IconPath = iconPath,
            Glyph = string.IsNullOrWhiteSpace(UrlShortcutGlyph) ? Icons.Public : UrlShortcutGlyph,
            AccentColorHex = ShortcutIconPalette.NormalizeColorHex(UrlShortcutAccentHex)
        };

        var existingIdx = _editingShortcutId.HasValue
            ? cfg.Items.FindIndex(e => e.Id == _editingShortcutId.Value)
            : -1;

        if (existingIdx >= 0)
        {
            cfg.Items[existingIdx] = entry;
        }
        else
        {
            cfg.Items.Add(entry);
        }

        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg);
        IsEditingUrlShortcut = false;
        _editingShortcutId = null;
        RebuildConfiguredShortcutsList(cfg);
        await PersistAndRefreshAsync();
    }

    private async Task MoveShortcutAsync(Guid entryId, int offset)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(_configuringInstance.ConfigJson);
        var idx = cfg.Items.FindIndex(e => e.Id == entryId);
        if (idx < 0)
        {
            return;
        }

        var target = Math.Clamp(idx + offset, 0, cfg.Items.Count - 1);
        if (target == idx)
        {
            return;
        }

        var moved = cfg.Items[idx];
        cfg.Items.RemoveAt(idx);
        cfg.Items.Insert(target, moved);

        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg);
        RebuildConfiguredShortcutsList(cfg);
        await PersistAndRefreshAsync();
    }

    private async Task DeleteShortcutAsync(Guid entryId)
    {
        if (_configuringInstance is null)
        {
            return;
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(_configuringInstance.ConfigJson);
        var removed = cfg.Items.FirstOrDefault(e => e.Id == entryId);
        if (removed is null)
        {
            return;
        }

        cfg.Items.Remove(removed);
        _configuringInstance.ConfigJson = HomeWidgetConfigSerializer.Serialize(cfg);

        if (!string.IsNullOrWhiteSpace(removed.IconPath)
            && !cfg.Items.Any(e => string.Equals(e.IconPath, removed.IconPath, StringComparison.OrdinalIgnoreCase)))
        {
            _shortcutIcons?.DeleteIconIfOwned(removed.IconPath);
        }

        RebuildConfiguredShortcutsList(cfg);
        await PersistAndRefreshAsync();
    }

    private void RebuildUrlPaletteChoices()
    {
        ShortcutGlyphChoices.Clear();
        foreach (var opt in ShortcutIconPalette.Glyphs)
        {
            ShortcutGlyphChoices.Add(new ShortcutGlyphChoiceViewModel(
                opt.Key,
                opt.Glyph,
                opt.Label,
                string.Equals(opt.Glyph, UrlShortcutGlyph, StringComparison.Ordinal),
                SelectUrlGlyph));
        }

        ShortcutColorChoices.Clear();
        foreach (var opt in ShortcutIconPalette.Colors)
        {
            ShortcutColorChoices.Add(new ShortcutColorChoiceViewModel(
                opt.Hex,
                opt.Label,
                string.Equals(opt.Hex, UrlShortcutAccentHex, StringComparison.OrdinalIgnoreCase),
                SelectUrlColor));
        }
    }

    private void SelectUrlGlyph(string glyph)
    {
        UrlShortcutGlyph = glyph;
        RebuildUrlPaletteChoices();
    }

    private void SelectUrlColor(string hex)
    {
        UrlShortcutAccentHex = ShortcutIconPalette.NormalizeColorHex(hex);
        RebuildUrlPaletteChoices();
    }

    private static string FormatShortUrlSubtitle(string? url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return AppResources.HomeWidgetShortcutsBadgeWeb;
        }

        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && !string.IsNullOrWhiteSpace(uri.Host)
            ? uri.Host
            : url;
    }
}
