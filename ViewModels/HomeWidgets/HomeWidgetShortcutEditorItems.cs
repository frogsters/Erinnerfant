using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// One configured shortcut row inside the caregiver editor for <c>shortcuts.appIcons</c> (issue #160).
/// </summary>
public sealed class ShortcutEditorItemViewModel
{
    /// <summary>Initializes a new instance of the <see cref="ShortcutEditorItemViewModel"/> class.</summary>
    public ShortcutEditorItemViewModel(
        Guid id,
        ShortcutIconKind kind,
        string title,
        string subtitle,
        string glyph,
        string accentColorHex,
        string? iconPath,
        bool canMoveUp,
        bool canMoveDown,
        Func<Guid, Task> onMoveUp,
        Func<Guid, Task> onMoveDown,
        Action<Guid> onEdit,
        Func<Guid, Task> onDelete)
    {
        Id = id;
        Kind = kind;
        Title = title;
        Subtitle = subtitle;
        Glyph = glyph;
        AccentColorHex = accentColorHex;
        IconPath = iconPath;
        HasIconImage = !string.IsNullOrWhiteSpace(iconPath) && File.Exists(iconPath);
        CanEdit = kind == ShortcutIconKind.Url;
        CanMoveUp = canMoveUp;
        CanMoveDown = canMoveDown;

        MoveUpDescription = string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetShortcutsMoveUpFormat, title);
        MoveDownDescription = string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetShortcutsMoveDownFormat, title);
        EditDescription = string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetShortcutsEditFormat, title);
        DeleteDescription = string.Format(CultureInfo.CurrentCulture, AppResources.HomeWidgetShortcutsDeleteFormat, title);

        MoveUpCommand = new AsyncRelayCommand(() => onMoveUp(id), () => CanMoveUp);
        MoveDownCommand = new AsyncRelayCommand(() => onMoveDown(id), () => CanMoveDown);
        EditCommand = new RelayCommand(() => onEdit(id), () => CanEdit);
        DeleteCommand = new AsyncRelayCommand(() => onDelete(id));
    }

    /// <summary>Gets the entry identifier.</summary>
    public Guid Id { get; }

    /// <summary>Gets the shortcut kind.</summary>
    public ShortcutIconKind Kind { get; }

    /// <summary>Gets the shortcut title.</summary>
    public string Title { get; }

    /// <summary>Gets the short type or URL subtitle.</summary>
    public string Subtitle { get; }

    /// <summary>Gets the Material icon glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the badge background color hex.</summary>
    public string AccentColorHex { get; }

    /// <summary>Gets the optional local icon image path.</summary>
    public string? IconPath { get; }

    /// <summary>Gets a value indicating whether an icon image file exists.</summary>
    public bool HasIconImage { get; }

    /// <summary>Gets a value indicating whether the glyph badge should be shown.</summary>
    public bool ShowsGlyphBadge => !HasIconImage;

    /// <summary>Gets a value indicating whether this entry can be edited (URL shortcuts).</summary>
    public bool CanEdit { get; }

    /// <summary>Gets a value indicating whether this entry can move up.</summary>
    public bool CanMoveUp { get; }

    /// <summary>Gets a value indicating whether this entry can move down.</summary>
    public bool CanMoveDown { get; }

    /// <summary>Gets the screen-reader label for Move Up.</summary>
    public string MoveUpDescription { get; }

    /// <summary>Gets the screen-reader label for Move Down.</summary>
    public string MoveDownDescription { get; }

    /// <summary>Gets the screen-reader label for Edit.</summary>
    public string EditDescription { get; }

    /// <summary>Gets the screen-reader label for Delete.</summary>
    public string DeleteDescription { get; }

    /// <summary>Gets the command moving this shortcut one position up.</summary>
    public IAsyncRelayCommand MoveUpCommand { get; }

    /// <summary>Gets the command moving this shortcut one position down.</summary>
    public IAsyncRelayCommand MoveDownCommand { get; }

    /// <summary>Gets the command opening the URL editor for this shortcut.</summary>
    public IRelayCommand EditCommand { get; }

    /// <summary>Gets the command removing this shortcut.</summary>
    public IAsyncRelayCommand DeleteCommand { get; }
}

/// <summary>
/// One selectable internal Erinnerfant area button in the shortcut section configurator (issue #160).
/// </summary>
public sealed class ShortcutAppChoiceViewModel
{
    /// <summary>Initializes a new instance of the <see cref="ShortcutAppChoiceViewModel"/> class.</summary>
    public ShortcutAppChoiceViewModel(string key, string label, string glyph, string accentColorHex, Func<string, Task> onAdd)
    {
        Key = key;
        Label = label;
        Glyph = glyph;
        AccentColorHex = accentColorHex;
        AddCommand = new AsyncRelayCommand(() => onAdd(key));
    }

    /// <summary>Gets the internal app key.</summary>
    public string Key { get; }

    /// <summary>Gets the German display label.</summary>
    public string Label { get; }

    /// <summary>Gets the Material icon glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the accent badge color hex.</summary>
    public string AccentColorHex { get; }

    /// <summary>Gets the command adding this internal app to the shortcut section.</summary>
    public IAsyncRelayCommand AddCommand { get; }
}

/// <summary>
/// Selectable Material icon option in the URL shortcut form (issue #160).
/// </summary>
public sealed class ShortcutGlyphChoiceViewModel
{
    /// <summary>Initializes a new instance of the <see cref="ShortcutGlyphChoiceViewModel"/> class.</summary>
    public ShortcutGlyphChoiceViewModel(string key, string glyph, string label, bool isSelected, Action<string> onSelect)
    {
        Key = key;
        Glyph = glyph;
        Label = label;
        IsSelected = isSelected;
        SelectCommand = new RelayCommand(() => onSelect(glyph));
    }

    /// <summary>Gets the option key.</summary>
    public string Key { get; }

    /// <summary>Gets the Material glyph.</summary>
    public string Glyph { get; }

    /// <summary>Gets the German accessible label.</summary>
    public string Label { get; }

    /// <summary>Gets a value indicating whether this glyph is selected.</summary>
    public bool IsSelected { get; }

    /// <summary>Gets the selection command.</summary>
    public IRelayCommand SelectCommand { get; }
}

/// <summary>
/// Selectable accent color swatch in the URL shortcut form (issue #160).
/// </summary>
public sealed class ShortcutColorChoiceViewModel
{
    /// <summary>Initializes a new instance of the <see cref="ShortcutColorChoiceViewModel"/> class.</summary>
    public ShortcutColorChoiceViewModel(string hex, string label, bool isSelected, Action<string> onSelect)
    {
        Hex = hex;
        Label = label;
        IsSelected = isSelected;
        SelectCommand = new RelayCommand(() => onSelect(hex));
    }

    /// <summary>Gets the hex color value.</summary>
    public string Hex { get; }

    /// <summary>Gets the German accessible color name.</summary>
    public string Label { get; }

    /// <summary>Gets a value indicating whether this color is selected.</summary>
    public bool IsSelected { get; }

    /// <summary>Gets the selection command.</summary>
    public IRelayCommand SelectCommand { get; }
}
