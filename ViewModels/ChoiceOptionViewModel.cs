using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One selectable choice inside a <see cref="ChoiceGroupViewModel"/>.
/// </summary>
public partial class ChoiceOptionViewModel : ObservableObject
{
    private readonly Action<ChoiceOptionViewModel> _select;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AccessibleName))]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="ChoiceOptionViewModel"/> class.
    /// </summary>
    public ChoiceOptionViewModel(Choice choice, Action<ChoiceOptionViewModel> select)
    {
        ArgumentNullException.ThrowIfNull(choice);
        Title = choice.Title;
        ShortTitle = choice.ShortTitle ?? choice.Title;
        Value = choice.Value;
        Glyph = choice.Glyph;
        _select = select;
    }

    /// <summary>Gets the localized caption.</summary>
    public string Title { get; }

    /// <summary>Gets the compact caption for tight layouts; the full <see cref="Title"/> if none was given.</summary>
    public string ShortTitle { get; }

    /// <summary>Gets the value stored when this option is chosen.</summary>
    public object Value { get; }

    /// <summary>Gets the optional icon glyph.</summary>
    public string? Glyph { get; }

    /// <summary>Gets a value indicating whether an icon is shown.</summary>
    public bool HasGlyph => Glyph is not null;

    /// <summary>Gets the caption announced by screen readers, including the selection state.</summary>
    public string AccessibleName => IsSelected ? $"{Title}, {AppResources.CommonSelectedHint}" : Title;

    [RelayCommand]
    private void Select() => _select(this);
}
