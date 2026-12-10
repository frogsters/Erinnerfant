namespace Erinnerfant.ViewModels;

/// <summary>
/// A titled single-choice group of settings options.
/// </summary>
public sealed class SettingGroupViewModel
{
    private readonly Action<object> _onSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="SettingGroupViewModel"/> class.
    /// </summary>
    /// <param name="title">Localized group title.</param>
    /// <param name="selected">Currently selected value.</param>
    /// <param name="options">The available choices.</param>
    /// <param name="onSelected">Called with the value of a newly chosen option.</param>
    public SettingGroupViewModel(
        string title,
        object selected,
        IEnumerable<(string Title, object Value)> options,
        Action<object> onSelected)
    {
        Title = title;
        _onSelected = onSelected;
        Options = options
            .Select(o => new SettingOptionViewModel(o.Title, o.Value, Select) { IsSelected = o.Value.Equals(selected) })
            .ToList();
    }

    /// <summary>Gets the localized group title.</summary>
    public string Title { get; }

    /// <summary>Gets the choices.</summary>
    public IReadOnlyList<SettingOptionViewModel> Options { get; }

    private void Select(SettingOptionViewModel chosen)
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
