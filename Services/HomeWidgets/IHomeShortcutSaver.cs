namespace Erinnerfant.Services.HomeWidgets;

/// <summary>
/// Describes an existing <c>shortcuts.appIcons</c> section on the start page that can receive a new URL shortcut (issue #161).
/// </summary>
public sealed record ShortcutTargetSection(
    Guid WidgetId,
    string DisplayTitle,
    int ItemCount,
    bool ContainsUrl);

/// <summary>
/// Input payload for saving a web link into a start-page shortcut section (issue #161).
/// </summary>
public sealed record SaveShortcutRequest(
    string Title,
    Uri Url,
    string? IconPath = null,
    string? Glyph = null,
    string? AccentColorHex = null,
    Guid? TargetWidgetId = null);

/// <summary>
/// Outcome of persisting a URL shortcut onto the start page (issue #161).
/// </summary>
public sealed record SaveShortcutResult(
    Guid WidgetId,
    Guid EntryId,
    bool CreatedNewSection,
    string SectionTitle);

/// <summary>
/// Persists shared or in-app web links into a <c>shortcuts.appIcons</c> start-page section,
/// automatically creating the section when none exists yet (issue #161).
/// </summary>
public interface IHomeShortcutSaver
{
    /// <summary>
    /// Returns all existing <c>shortcuts.appIcons</c> sections in start-page order and indicates
    /// whether <paramref name="checkDuplicateUrl"/> is already present in each section.
    /// </summary>
    Task<IReadOnlyList<ShortcutTargetSection>> GetTargetSectionsAsync(
        Uri? checkDuplicateUrl = null,
        CancellationToken ct = default);

    /// <summary>
    /// Appends a URL shortcut to the requested (or sole) <c>shortcuts.appIcons</c> section,
    /// or creates a new section at the bottom of the start page if none exists.
    /// </summary>
    Task<SaveShortcutResult> SaveUrlShortcutAsync(
        SaveShortcutRequest request,
        CancellationToken ct = default);
}
