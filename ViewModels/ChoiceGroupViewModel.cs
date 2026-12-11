namespace Erinnerfant.ViewModels;

/// <summary>
/// A titled single-choice group, e.g. a settings option or the type of a new list.
/// </summary>
public sealed class ChoiceGroupViewModel
{
    private readonly Action<object> _onSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChoiceGroupViewModel"/> class.
    /// </summary>
    /// <param name="title">Localized group title.</param>
    /// <param name="selected">Currently selected value.</param>
    /// <param name="choices">The available choices.</param>
    /// <param name="onSelected">Called with the value of a newly chosen option.</param>
    /// <param name="hint">Optional localized explanation shown below the title.</param>
    public ChoiceGroupViewModel(
        string title,
        object selected,
        IEnumerable<Choice> choices,
        Action<object> onSelected,
        string? hint = null)
    {
        Title = title;
        Hint = hint;
        _onSelected = onSelected;
        Options = choices
            .Select(c => new ChoiceOptionViewModel(c, Select) { IsSelected = c.Value.Equals(selected) })
            .ToList();
    }

    /// <summary>Gets the localized group title.</summary>
    public string Title { get; }

    /// <summary>Gets the optional localized explanation shown below the title.</summary>
    public string? Hint { get; }

    /// <summary>Gets whether <see cref="Hint"/> is shown.</summary>
    public bool HasHint => !string.IsNullOrEmpty(Hint);

    /// <summary>Gets the choices.</summary>
    public IReadOnlyList<ChoiceOptionViewModel> Options { get; }

    private void Select(ChoiceOptionViewModel chosen)
    {
        if (chosen.IsSelected)
        {
            return;
        }

        foreach (var option in Options)
        {
            option.IsSelected = option == chosen;
        }

        _onSelected(chosen.Value);
    }
}
