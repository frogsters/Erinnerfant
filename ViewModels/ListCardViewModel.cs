using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One list card in the list overview with type, title and progress.
/// </summary>
public sealed partial class ListCardViewModel
{
    private readonly Func<Guid, Task> _open;

    /// <summary>
    /// Initializes a new instance of the <see cref="ListCardViewModel"/> class.
    /// </summary>
    /// <param name="summary">The list and its progress.</param>
    /// <param name="open">Called with the list id when the card is tapped.</param>
    public ListCardViewModel(ListSummary summary, Func<Guid, Task> open)
    {
        ArgumentNullException.ThrowIfNull(summary);
        Id = summary.List.Id;
        Title = summary.List.Title;
        TypeName = ListTypePresentation.GetName(summary.List.Type);
        Glyph = ListTypePresentation.GetGlyph(summary.List.Type);
        ProgressText = summary.Counts.Total == 0
            ? AppResources.ListProgressEmpty
            : string.Format(AppResources.ListProgressFormat, summary.Counts.Checked, summary.Counts.Total);
        _open = open;
    }

    /// <summary>Gets the list id.</summary>
    public Guid Id { get; }

    /// <summary>Gets the list title.</summary>
    public string Title { get; }

    /// <summary>Gets the localized list type.</summary>
    public string TypeName { get; }

    /// <summary>Gets the icon glyph of the list type.</summary>
    public string Glyph { get; }

    /// <summary>Gets the progress, e.g. "2 von 5 erledigt".</summary>
    public string ProgressText { get; }

    /// <summary>Gets the text announced by screen readers.</summary>
    public string AccessibleName => $"{Title}, {TypeName}, {ProgressText}";

    [RelayCommand]
    private Task OpenAsync() => _open(Id);
}
