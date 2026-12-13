using System.Globalization;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One open list on the start page (issue #11): type, name, a preview of the first open entries and how many are
/// still open. Long lists such as a packing list stay compact; a tap opens the whole list in an overlay. The three-dot
/// button or a long press opens the shared action sheet with "Abhaken" and "Ganze Liste öffnen" (issue #64).
/// </summary>
public sealed partial class DashboardListWidgetViewModel : ActionMenuItemViewModel
{
    /// <summary>Most open entries previewed on the widget.</summary>
    public const int MaxPreviewItems = 2;

    /// <summary>Longest preview line before it is shortened with an ellipsis.</summary>
    public const int MaxPreviewLength = 28;

    private const string Ellipsis = "…";

    private readonly Func<Guid, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardListWidgetViewModel"/> class.
    /// </summary>
    /// <param name="details">The list with its entries.</param>
    /// <param name="open">Called with the list id when the widget is tapped; opens the list in the overlay.</param>
    /// <param name="openFullList">Called with the list id to open the full list page.</param>
    /// <param name="coordinator">Shows the action sheet of the start page.</param>
    public DashboardListWidgetViewModel(
        ListDetails details,
        Func<Guid, Task> open,
        Func<Guid, Task> openFullList,
        WidgetActionMenuViewModel coordinator)
        : base(coordinator)
    {
        ArgumentNullException.ThrowIfNull(open);
        ArgumentNullException.ThrowIfNull(openFullList);
        ArgumentNullException.ThrowIfNull(details);
        Id = details.List.Id;
        Title = details.List.Title;
        TypeName = ListTypePresentation.GetName(details.List.Type);
        Glyph = ListTypePresentation.GetGlyph(details.List.Type);

        var openItems = details.Items.Where(i => !i.IsChecked).OrderBy(i => i.SortOrder).ToList();
        OpenCount = openItems.Count;
        PreviewItems = openItems.Take(MaxPreviewItems).Select((item, index) =>
            Shorten(item.Text, index == MaxPreviewItems - 1 && openItems.Count > MaxPreviewItems)).ToList();
        var remaining = OpenCount - PreviewItems.Count;
        RemainingText = remaining > 0
            ? string.Format(CultureInfo.CurrentCulture, AppResources.DashboardListRemainingFormat, remaining)
            : string.Empty;
        OpenCountText = details.Items.Count == 0
            ? AppResources.DashboardListEmptyItems
            : string.Format(CultureInfo.CurrentCulture, AppResources.DashboardListOpenCountFormat, OpenCount);
        _open = open;
        var id = Id;
        SetMenuActions(
        [
            (AppResources.DashboardListMenuCheckOff, Icons.CheckCircle, () => open(id)),
            (AppResources.DashboardListOverlayOpenFull, Icons.Lists, () => openFullList(id))
        ]);
    }

    /// <summary>Gets the list id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the list name.</summary>
    public string Title { get; }

    /// <summary>Gets the localized list type, e.g. "Einkauf".</summary>
    public string TypeName { get; }

    /// <summary>Gets the icon glyph of the list type.</summary>
    public string Glyph { get; }

    /// <summary>Gets the number of entries not yet checked off.</summary>
    public int OpenCount { get; }

    /// <summary>Gets the type and the open entries, e.g. "Einkauf · 3 offen".</summary>
    public string SummaryText => $"{TypeName} · {OpenCountText}";

    /// <summary>Gets the number of open entries as a phrase, e.g. "3 offen", or "Noch leer" for a list without entries.</summary>
    public string OpenCountText { get; }

    /// <summary>Gets up to <see cref="MaxPreviewItems"/> open entries, shortened with an ellipsis where needed.</summary>
    public IReadOnlyList<string> PreviewItems { get; }

    /// <summary>Gets a value indicating whether open entries are previewed.</summary>
    public bool HasPreview => PreviewItems.Count > 0;

    /// <summary>Gets the open entries beyond the preview, e.g. "+ 18 weitere offen"; empty if none.</summary>
    public string RemainingText { get; }

    /// <summary>Gets a value indicating whether <see cref="RemainingText"/> is shown.</summary>
    public bool HasRemaining => RemainingText.Length > 0;

    /// <inheritdoc />
    public override string MenuTitle => Title;

    /// <inheritdoc />
    public override string MenuSubtitle => SummaryText;

    /// <summary>Gets the text announced by screen readers.</summary>
    public override string AccessibleName => $"{Title}, {TypeName}, {OpenCountText}";

    /// <summary>Shortens <paramref name="text"/> to <see cref="MaxPreviewLength"/> characters and ends it with an ellipsis when it is cut or more entries follow.</summary>
    public static string Shorten(string text, bool moreFollow)
    {
        ArgumentNullException.ThrowIfNull(text);
        var trimmed = text.Trim();
        if (trimmed.Length > MaxPreviewLength)
        {
            return trimmed[..(MaxPreviewLength - 1)].TrimEnd() + Ellipsis;
        }

        return moreFollow ? trimmed + Ellipsis : trimmed;
    }

    /// <summary>
    /// Gets a value indicating whether <paramref name="other"/> shows the same widget: the same list, title, type, counts
    /// and preview (issue #54), so a reload can keep this instance.
    /// </summary>
    public bool ShowsSameAs(DashboardListWidgetViewModel other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return Id == other.Id
            && Title == other.Title
            && TypeName == other.TypeName
            && Glyph == other.Glyph
            && OpenCount == other.OpenCount
            && OpenCountText == other.OpenCountText
            && RemainingText == other.RemainingText
            && PreviewItems.SequenceEqual(other.PreviewItems);
    }

    [RelayCommand]
    private Task OpenAsync() => _open(Id);
}
