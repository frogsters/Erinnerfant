namespace Erinnerfant.ViewModels;

/// <summary>A group of the contacts page with its contact tiles (issue #119).</summary>
/// <param name="Title">The heading, e.g. "Familie".</param>
/// <param name="Items">The tiles.</param>
public sealed record ContactBookSectionViewModel(string Title, IReadOnlyList<ContactBookItemViewModel> Items);
