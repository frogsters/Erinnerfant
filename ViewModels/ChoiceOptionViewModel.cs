using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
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
        Preview = choice.Preview;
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

    /// <summary>Gets the graphical preview of this option on a visual selection card (issue #126), or <see langword="null"/>.</summary>
    public ChoicePreview? Preview { get; }

    /// <summary>Gets whether this option shows the phone wireframe of a help button style.</summary>
    public bool IsHelpButtonPreview => Preview?.Kind == ChoicePreviewKind.HelpButton;

    /// <summary>Gets whether this option shows a mini screen in the colors of a theme.</summary>
    public bool IsThemePreview => Preview?.Kind == ChoicePreviewKind.Theme;

    /// <summary>Gets whether this option shows a mini card of a contrast level.</summary>
    public bool IsContrastPreview => Preview?.Kind == ChoicePreviewKind.Contrast;

    /// <summary>Gets whether this option shows the stepped "Aa" sample of a text size.</summary>
    public bool IsTextSizePreview => Preview?.Kind == ChoicePreviewKind.TextSize;

    /// <summary>Gets whether this option shows the mini phone of the home screen choice (issue #131).</summary>
    public bool IsHomeScreenPreview => Preview?.Kind == ChoicePreviewKind.HomeScreen;

    /// <summary>Gets whether this option shows the mini phone of the pinning choice (issue #131).</summary>
    public bool IsPinningPreview => Preview?.Kind == ChoicePreviewKind.Pinning;

    /// <summary>Gets whether this option shows the mini start page of the simple view choice (issue #131).</summary>
    public bool IsStartPageLookPreview => Preview?.Kind == ChoicePreviewKind.StartPageLook;

    /// <summary>Gets whether this option shows the mini briefing of the read-aloud choice (issue #131).</summary>
    public bool IsReadAloudPreview => Preview?.Kind == ChoicePreviewKind.ReadAloud;

    /// <summary>Gets whether this option shows the mini header of the Eli choice (issue #131).</summary>
    public bool IsMascotPreview => Preview?.Kind == ChoicePreviewKind.Mascot;

    /// <summary>Gets whether this option shows a button presentation mode (issue #134).</summary>
    public bool IsButtonPresentationPreview => Preview?.Kind == ChoicePreviewKind.ButtonPresentation;

    /// <summary>Gets a value indicating whether an icon is shown.</summary>
    public bool HasGlyph => Glyph is not null;

    /// <summary>Gets the caption announced by screen readers, including the selection state.</summary>
    public string AccessibleName => IsSelected ? $"{Title}, {AppResources.CommonSelectedHint}" : Title;

    [RelayCommand]
    private void Select() => _select(this);
}
