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
    /// <param name="preferSegmentedRow">
    /// Whether the options may be shown side by side in a single row. Only admin settings opt in; the group falls back
    /// to the vertical list unless it has <see cref="MinSegments"/> to <see cref="MaxSegments"/> options.
    /// </param>
    public ChoiceGroupViewModel(
        string title,
        object selected,
        IEnumerable<Choice> choices,
        Action<object> onSelected,
        string? hint = null,
        bool preferSegmentedRow = false)
    {
        Title = title;
        Hint = hint;
        _onSelected = onSelected;
        Options = choices
            .Select(c => new ChoiceOptionViewModel(c, Select) { IsSelected = c.Value.Equals(selected) })
            .ToList();
        UsesSegmentedRow = preferSegmentedRow && Options.Count is >= MinSegments and <= MaxSegments;
    }

    /// <summary>The fewest options a segmented row is used for; two options stay a vertical list.</summary>
    public const int MinSegments = 3;

    /// <summary>The most options a segmented row is used for; more would not fit a phone width without clipping.</summary>
    public const int MaxSegments = 5;

    /// <summary>Gets the localized group title.</summary>
    public string Title { get; }

    /// <summary>Gets the optional localized explanation shown below the title.</summary>
    public string? Hint { get; }

    /// <summary>Gets whether <see cref="Hint"/> is shown.</summary>
    public bool HasHint => !string.IsNullOrEmpty(Hint);

    /// <summary>Gets the choices.</summary>
    public IReadOnlyList<ChoiceOptionViewModel> Options { get; }

    /// <summary>Gets whether the options are shown side by side in a single row (admin settings with 3 to 5 options).</summary>
    public bool UsesSegmentedRow { get; }

    /// <summary>Gets whether the options are shown one per line, which is the layout for everything but a segmented row.</summary>
    public bool UsesVerticalList => !UsesSegmentedRow;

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
