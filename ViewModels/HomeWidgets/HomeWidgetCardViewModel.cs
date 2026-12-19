using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Services.HomeWidgets;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels.HomeWidgets;

/// <summary>
/// Reusable runtime view model for dynamic start-page widgets (issue #149).
/// Supports icon-style kiosk shortcuts, large KPI displays (clock, alarm, weather, next appointment)
/// and multi-line cards (calls, tasks, diary, lists, games, news).
/// </summary>
public partial class HomeWidgetCardViewModel : ObservableObject, IHomeWidgetViewModel
{
    private readonly Func<CancellationToken, Task>? _refreshAction;
    private readonly Func<Task>? _openAction;
    private readonly Action? _onActivate;
    private readonly Action? _onDeactivate;
    private readonly ILogger _logger;

    [ObservableProperty]
    private bool isVisible = true;

    [ObservableProperty]
    private string title = string.Empty;

    [ObservableProperty]
    private string glyph = string.Empty;

    [ObservableProperty]
    private string primaryValue = string.Empty;

    [ObservableProperty]
    private string subtitle = string.Empty;

    [ObservableProperty]
    private string actionLabel = string.Empty;

    [ObservableProperty]
    private string accessibleDescription = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeWidgetCardViewModel"/> class.
    /// </summary>
    public HomeWidgetCardViewModel(
        HomeWidgetInstance instance,
        ILogger logger,
        Func<CancellationToken, Task>? refreshAction = null,
        Func<Task>? openAction = null,
        Action? onActivate = null,
        Action? onDeactivate = null,
        bool isIconStyle = false,
        bool isLargeDisplay = false,
        bool isShortcutGrid = false)
    {
        ArgumentNullException.ThrowIfNull(instance);
        InstanceId = instance.Id;
        TypeKey = instance.TypeKey;
        Size = instance.Size;
        IsIconStyle = isIconStyle;
        IsLargeDisplay = isLargeDisplay;
        IsShortcutGrid = isShortcutGrid;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _refreshAction = refreshAction;
        _openAction = openAction;
        _onActivate = onActivate;
        _onDeactivate = onDeactivate;
        OpenCommand = new AsyncRelayCommand(OpenAsync);
    }

    /// <inheritdoc />
    public Guid InstanceId { get; }

    /// <inheritdoc />
    public string TypeKey { get; }

    /// <inheritdoc />
    public HomeWidgetSize Size { get; }

    /// <summary>Gets a value indicating whether this widget renders as a large centered app icon tile (kiosk replacement).</summary>
    public bool IsIconStyle { get; }

    /// <summary>Gets a value indicating whether this widget emphasizes <see cref="PrimaryValue"/> in large type.</summary>
    public bool IsLargeDisplay { get; }

    /// <summary>Gets a value indicating whether this widget renders as a borderless pure app-icon grid (issue #160).</summary>
    public bool IsShortcutGrid { get; }

    /// <summary>Gets a value indicating whether this widget renders as a standard card.</summary>
    public bool IsStandardCard => !IsIconStyle && !IsLargeDisplay && !IsShortcutGrid;

    /// <summary>Gets a value indicating whether <see cref="Title"/> is non-empty.</summary>
    public bool HasTitle => !string.IsNullOrWhiteSpace(Title);

    /// <summary>Gets a value indicating whether this widget uses the tall <see cref="HomeWidgetSize.Large"/> presentation.</summary>
    public bool IsTall => Size == HomeWidgetSize.Large;

    /// <summary>Gets the minimum card height in dp so <see cref="HomeWidgetSize.Large"/> cards are visibly taller than <see cref="HomeWidgetSize.Wide"/> cards.</summary>
    public double CardMinimumHeight => IsIconStyle || IsLargeDisplay ? 116 : (IsTall ? 196 : 96);

    /// <summary>Gets a value indicating whether <see cref="PrimaryValue"/> is non-empty.</summary>
    public bool HasPrimaryValue => !string.IsNullOrWhiteSpace(PrimaryValue);

    /// <summary>Gets a value indicating whether <see cref="Subtitle"/> is non-empty.</summary>
    public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

    /// <summary>Gets a value indicating whether <see cref="ActionLabel"/> is non-empty.</summary>
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionLabel);

    /// <summary>Gets a value indicating whether <see cref="Lines"/> contains any items.</summary>
    public bool HasLines => Lines.Count > 0;

    /// <summary>Gets the optional list of lines displayed inside the widget card.</summary>
    public ObservableCollection<HomeWidgetLineItem> Lines { get; } = new();

    /// <summary>Gets the rows of pure app-icon tiles when <see cref="IsShortcutGrid"/> is <c>true</c> (issue #160).</summary>
    public ObservableCollection<HomeWidgetShortcutRowViewModel> ShortcutRows { get; } = new();

    /// <summary>Gets a value indicating whether <see cref="ShortcutRows"/> contains any rows.</summary>
    public bool HasShortcutRows => ShortcutRows.Count > 0;

    /// <summary>Gets the primary tap command opening the widget's target app or detail page.</summary>
    public IAsyncRelayCommand OpenCommand { get; }

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken ct = default)
    {
        if (_refreshAction is null)
        {
            return;
        }

        try
        {
            await _refreshAction(ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            // Expected when leaving the page.
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Home widget {TypeKey} ({InstanceId}) refresh failed", TypeKey, InstanceId);
            IsVisible = false;
        }
    }

    /// <inheritdoc />
    public void Activate() => _onActivate?.Invoke();

    /// <inheritdoc />
    public void Deactivate() => _onDeactivate?.Invoke();

    /// <summary>Chunks <paramref name="tiles"/> into rows of <paramref name="columns"/> and replaces <see cref="ShortcutRows"/>.</summary>
    public void SetShortcutTiles(IReadOnlyList<HomeWidgetShortcutTileItem> tiles, int columns = 3)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        var cols = Math.Max(1, columns);
        ShortcutRows.Clear();
        for (var i = 0; i < tiles.Count; i += cols)
        {
            var count = Math.Min(cols, tiles.Count - i);
            var rowItems = new List<HomeWidgetShortcutTileItem>(count);
            for (var j = 0; j < count; j++)
            {
                rowItems.Add(tiles[i + j]);
            }

            ShortcutRows.Add(new HomeWidgetShortcutRowViewModel(cols, rowItems));
        }

        OnPropertyChanged(nameof(HasShortcutRows));
    }

    /// <summary>Replaces <see cref="Lines"/> and notifies <see cref="HasLines"/>.</summary>
    public void SetLines(IEnumerable<HomeWidgetLineItem> items)
    {
        Lines.Clear();
        foreach (var item in items)
        {
            Lines.Add(item);
        }

        OnPropertyChanged(nameof(HasLines));
    }

    partial void OnTitleChanged(string value) => OnPropertyChanged(nameof(HasTitle));

    partial void OnPrimaryValueChanged(string value) => OnPropertyChanged(nameof(HasPrimaryValue));

    partial void OnSubtitleChanged(string value) => OnPropertyChanged(nameof(HasSubtitle));

    partial void OnActionLabelChanged(string value) => OnPropertyChanged(nameof(HasAction));

    private async Task OpenAsync()
    {
        if (_openAction is null)
        {
            return;
        }

        try
        {
            await _openAction();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opening home widget {TypeKey} ({InstanceId}) failed", TypeKey, InstanceId);
        }
    }
}
