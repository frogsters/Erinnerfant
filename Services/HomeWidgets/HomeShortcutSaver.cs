using Erinnerfant.Data;
using Erinnerfant.Models.HomeWidgets;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Default <see cref="IHomeShortcutSaver"/> backed by <see cref="IHomeWidgetLayoutRepository"/> (issue #161).
/// </summary>
public sealed class HomeShortcutSaver : IHomeShortcutSaver
{
    private readonly IHomeWidgetLayoutRepository _repository;
    private readonly IHomeWidgetMigrationService _migration;
    private readonly ILogger<HomeShortcutSaver> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="HomeShortcutSaver"/> class.
    /// </summary>
    public HomeShortcutSaver(
        IHomeWidgetLayoutRepository repository,
        IHomeWidgetMigrationService migration,
        ILogger<HomeShortcutSaver> logger)
    {
        _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        _migration = migration ?? throw new ArgumentNullException(nameof(migration));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<ShortcutTargetSection>> GetTargetSectionsAsync(
        Uri? checkDuplicateUrl = null,
        CancellationToken ct = default)
    {
        await _migration.EnsureMigratedAsync(ct).ConfigureAwait(false);
        var all = await _repository.GetAllAsync(ct).ConfigureAwait(false);

        var sections = new List<ShortcutTargetSection>();
        foreach (var instance in all)
        {
            if (!string.Equals(instance.TypeKey, HomeWidgetTypes.ShortcutsAppIcons, StringComparison.Ordinal))
            {
                continue;
            }

            var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(instance.ConfigJson);
            var title = ResolveSectionTitle(cfg.SectionTitle);
            var containsUrl = checkDuplicateUrl is not null
                && cfg.Items.Any(item =>
                    item.Kind == ShortcutIconKind.Url
                    && AreSameUrl(item.Url, checkDuplicateUrl));

            sections.Add(new ShortcutTargetSection(instance.Id, title, cfg.Items.Count, containsUrl));
        }

        return sections;
    }

    /// <inheritdoc />
    public async Task<SaveShortcutResult> SaveUrlShortcutAsync(
        SaveShortcutRequest request,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Url);

        if (!ShortcutUrlValidator.TryNormalize(request.Url.AbsoluteUri, out var normalizedUri) || normalizedUri is null)
        {
            throw new ArgumentException("Only valid http/https URLs can be saved as shortcuts.", nameof(request));
        }

        var cleanTitle = string.IsNullOrWhiteSpace(request.Title)
            ? SharedLinkParser.CleanHostName(normalizedUri)
            : request.Title.Trim();

        await _migration.EnsureMigratedAsync(ct).ConfigureAwait(false);
        var all = await _repository.GetAllAsync(ct).ConfigureAwait(false);

        var shortcutWidgets = all
            .Where(w => string.Equals(w.TypeKey, HomeWidgetTypes.ShortcutsAppIcons, StringComparison.Ordinal))
            .ToList();

        HomeWidgetInstance target;
        var createdNewSection = false;

        if (request.TargetWidgetId.HasValue
            && shortcutWidgets.FirstOrDefault(w => w.Id == request.TargetWidgetId.Value) is { } explicitTarget)
        {
            target = explicitTarget;
        }
        else if (shortcutWidgets.Count > 0)
        {
            target = shortcutWidgets[0];
        }
        else
        {
            createdNewSection = true;
            var nextPosition = all.Count == 0 ? 0 : all.Max(w => w.Position) + 1;
            target = new HomeWidgetInstance
            {
                Id = Guid.NewGuid(),
                TypeKey = HomeWidgetTypes.ShortcutsAppIcons,
                Position = nextPosition,
                Size = HomeWidgetSize.Wide,
                IsVisible = true,
                ConfigJson = HomeWidgetConfigSerializer.Serialize(new ShortcutIconsWidgetConfig()),
                UpdatedAtUtc = DateTime.UtcNow
            };
        }

        var cfg = HomeWidgetConfigSerializer.Deserialize<ShortcutIconsWidgetConfig>(target.ConfigJson);
        var entry = new ShortcutIconEntry
        {
            Id = Guid.NewGuid(),
            Kind = ShortcutIconKind.Url,
            Title = cleanTitle,
            Url = normalizedUri.AbsoluteUri,
            IconPath = string.IsNullOrWhiteSpace(request.IconPath) ? null : request.IconPath.Trim(),
            Glyph = string.IsNullOrWhiteSpace(request.Glyph) ? Icons.Public : request.Glyph,
            AccentColorHex = ShortcutIconPalette.NormalizeColorHex(request.AccentColorHex)
        };

        var updatedItems = new List<ShortcutIconEntry>(cfg.Items.Count + 1);
        updatedItems.AddRange(cfg.Items);
        updatedItems.Add(entry);

        var updatedCfg = cfg with { Items = updatedItems };
        target.ConfigJson = HomeWidgetConfigSerializer.Serialize(updatedCfg);
        target.IsVisible = true;
        target.UpdatedAtUtc = DateTime.UtcNow;

        await _repository.SaveAsync(target, ct).ConfigureAwait(false);

        var sectionTitle = ResolveSectionTitle(updatedCfg.SectionTitle);
        _logger.LogInformation(
            "Saved URL shortcut {Title} ({Url}) into widget {WidgetId} (createdNewSection={CreatedNewSection})",
            cleanTitle,
            normalizedUri.AbsoluteUri,
            target.Id,
            createdNewSection);

        return new SaveShortcutResult(target.Id, entry.Id, createdNewSection, sectionTitle);
    }

    private static string ResolveSectionTitle(string? customTitle) =>
        string.IsNullOrWhiteSpace(customTitle)
            ? AppResources.HomeWidgetShortcutsAppIconsTitle
            : customTitle.Trim();

    private static bool AreSameUrl(string? existingRaw, Uri candidate)
    {
        if (string.IsNullOrWhiteSpace(existingRaw))
        {
            return false;
        }

        if (!ShortcutUrlValidator.TryNormalize(existingRaw, out var existingUri) || existingUri is null)
        {
            return string.Equals(
                existingRaw.Trim().TrimEnd('/'),
                candidate.AbsoluteUri.TrimEnd('/'),
                StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(
            existingUri.AbsoluteUri.TrimEnd('/'),
            candidate.AbsoluteUri.TrimEnd('/'),
            StringComparison.OrdinalIgnoreCase);
    }
}
