using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Features;
using Erinnerfant.ViewModels.HomeWidgets;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets.Providers;

/// <summary>
/// Start-page widget provider rendering a pure app-icon section that mixes arrangeable internal Erinnerfant apps
/// and custom URL shortcuts with cached favicons, custom photos or Material symbols (issue #160).
/// </summary>
public sealed class ShortcutsAppIconsWidgetProvider : IHomeWidgetProvider
{
    /// <summary>Number of app-icon tiles per row for senior-friendly touch targets.</summary>
    public const int ColumnsPerRow = 3;

    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IShortcutLauncher _shortcutLauncher;
    private readonly ILogger<ShortcutsAppIconsWidgetProvider> _logger;

    /// <summary>Initializes a new instance of the <see cref="ShortcutsAppIconsWidgetProvider"/> class.</summary>
    public ShortcutsAppIconsWidgetProvider(
        IFeatureFlagService features,
        INavigationService navigation,
        IShortcutLauncher shortcutLauncher,
        ILogger<ShortcutsAppIconsWidgetProvider> logger)
    {
        _features = features ?? throw new ArgumentNullException(nameof(features));
        _navigation = navigation ?? throw new ArgumentNullException(nameof(navigation));
        _shortcutLauncher = shortcutLauncher ?? throw new ArgumentNullException(nameof(shortcutLauncher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public HomeWidgetDescriptor Descriptor { get; } = new(
        HomeWidgetTypes.ShortcutsAppIcons,
        HomeWidgetCategory.Apps,
        AppResources.HomeWidgetShortcutsAppIconsTitle,
        AppResources.HomeWidgetShortcutsAppIconsDesc,
        Icons.Apps,
        [HomeWidgetSize.Wide],
        HomeWidgetSize.Wide,
        AllowMultiple: true,
        IsConfigurable: true);

    /// <inheritdoc />
    public IReadOnlyList<HomeWidgetOption> Options { get; } =
    [
        new("items", AppResources.HomeWidgetShortcutsConfigOption, HomeWidgetOptionKind.ShortcutIcons)
    ];

    /// <inheritdoc />
    public Task<HomeWidgetAvailability> GetAvailabilityAsync(HomeWidgetInstance instance, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(instance);
        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(instance.ConfigJson);
        var active = FilterActiveEntries(cfg.Items);
        return Task.FromResult(active.Count > 0
            ? HomeWidgetAvailability.Available
            : HomeWidgetAvailability.HiddenNoData);
    }

    /// <inheritdoc />
    public IHomeWidgetViewModel CreateViewModel(HomeWidgetInstance instance)
    {
        ArgumentNullException.ThrowIfNull(instance);
        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(instance.ConfigJson);
        var active = FilterActiveEntries(cfg.Items);

        var title = string.IsNullOrWhiteSpace(cfg.SectionTitle)
            ? AppResources.HomeWidgetShortcutsAppIconsTitle
            : cfg.SectionTitle.Trim();

        var card = new HomeWidgetCardViewModel(
            instance,
            _logger,
            isShortcutGrid: true)
        {
            Title = title,
            Glyph = Icons.Apps,
            AccessibleDescription = title
        };

        var tiles = new List<HomeWidgetShortcutTileItem>(active.Count);
        foreach (var entry in active)
        {
            if (entry.Kind == ShortcutIconKind.InternalApp)
            {
                var target = HomeWidgetIconCatalog.FindOrDefault(entry.TargetAppKey);
                var label = string.IsNullOrWhiteSpace(entry.Title) ? target.Label : entry.Title.Trim();
                var color = string.IsNullOrWhiteSpace(entry.AccentColorHex)
                    ? ShortcutIconPalette.ColorForInternalApp(target.Key)
                    : ShortcutIconPalette.NormalizeColorHex(entry.AccentColorHex);

                tiles.Add(new HomeWidgetShortcutTileItem(
                    entry.Id,
                    label,
                    target.Glyph,
                    color,
                    entry.IconPath,
                    () => _navigation.GoToAsync(target.Route)));
            }
            else
            {
                var label = string.IsNullOrWhiteSpace(entry.Title)
                    ? AppResources.WebShortcutTitleFallback
                    : entry.Title.Trim();
                var glyph = string.IsNullOrWhiteSpace(entry.Glyph) ? Icons.Public : entry.Glyph;
                var color = ShortcutIconPalette.NormalizeColorHex(entry.AccentColorHex);
                var url = entry.Url;

                tiles.Add(new HomeWidgetShortcutTileItem(
                    entry.Id,
                    label,
                    glyph,
                    color,
                    entry.IconPath,
                    () => _shortcutLauncher.OpenUrlAsync(url, label)));
            }
        }

        card.SetShortcutTiles(tiles, ColumnsPerRow);
        card.IsVisible = tiles.Count > 0;
        return card;
    }

    private List<ShortcutIconEntry> FilterActiveEntries(List<ShortcutIconEntry>? entries)
    {
        var result = new List<ShortcutIconEntry>();
        if (entries is null || entries.Count == 0)
        {
            return result;
        }

        foreach (var entry in entries)
        {
            if (entry.Kind == ShortcutIconKind.InternalApp)
            {
                var target = HomeWidgetIconCatalog.FindOrDefault(entry.TargetAppKey);
                if (target.RequiredFeature is not null && !_features.IsEnabled(target.RequiredFeature))
                {
                    continue;
                }

                result.Add(entry);
            }
            else if (ShortcutUrlValidator.TryNormalize(entry.Url, out _))
            {
                result.Add(entry);
            }
        }

        return result;
    }
}
