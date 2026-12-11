using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// An entry suggestion below the input of the list detail page; tapping it adds the entry.
/// </summary>
public sealed partial class ItemSuggestionViewModel
{
    private readonly Func<string, Task> _select;

    /// <summary>
    /// Initializes a new instance of the <see cref="ItemSuggestionViewModel"/> class.
    /// </summary>
    /// <param name="text">The suggested entry text.</param>
    /// <param name="select">Called with <paramref name="text"/> when the user taps the suggestion.</param>
    public ItemSuggestionViewModel(string text, Func<string, Task> select)
    {
        ArgumentNullException.ThrowIfNull(select);
        Text = text;
        _select = select;
    }

    /// <summary>Gets the suggested entry text.</summary>
    public string Text { get; }

    /// <summary>Gets the text announced by screen readers.</summary>
    public string AccessibleName => string.Format(AppResources.ListDetailSuggestionAccessibleFormat, Text);

    [RelayCommand]
    private Task SelectAsync() => _select(Text);
}
