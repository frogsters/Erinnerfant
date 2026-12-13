using System.Windows.Input;

namespace Erinnerfant.Controls;

/// <summary>
/// Shared calm header of the sections of the start page and the app drawer: an accent line, the title as a level 2
/// heading and an optional text action on the right. The line is faint and can be hidden without losing its room (issue #81).
/// </summary>
public partial class SectionHeaderView : ContentView
{
    /// <summary>Bindable property of <see cref="Title"/>.</summary>
    public static readonly BindableProperty TitleProperty =
        BindableProperty.Create(nameof(Title), typeof(string), typeof(SectionHeaderView), string.Empty);

    /// <summary>Bindable property of <see cref="ShowsDivider"/>.</summary>
    public static readonly BindableProperty ShowsDividerProperty =
        BindableProperty.Create(nameof(ShowsDivider), typeof(bool), typeof(SectionHeaderView), true, propertyChanged: (bindable, _, _) => ((SectionHeaderView)bindable).OnPropertyChanged(nameof(DividerOpacity)));

    /// <summary>Bindable property of <see cref="ActionText"/>.</summary>
    public static readonly BindableProperty ActionTextProperty =
        BindableProperty.Create(nameof(ActionText), typeof(string), typeof(SectionHeaderView), null, propertyChanged: OnActionChanged);

    /// <summary>Bindable property of <see cref="ActionCommand"/>.</summary>
    public static readonly BindableProperty ActionCommandProperty =
        BindableProperty.Create(nameof(ActionCommand), typeof(ICommand), typeof(SectionHeaderView), null, propertyChanged: OnActionChanged);

    /// <summary>
    /// Initializes a new instance of the <see cref="SectionHeaderView"/> class.
    /// </summary>
    public SectionHeaderView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the section title.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the faint line above the title is drawn (issue #81); hidden it keeps its room,
    /// so the spacing of the section does not change. The line of the first section of the start page is hidden.
    /// </summary>
    public bool ShowsDivider
    {
        get => (bool)GetValue(ShowsDividerProperty);
        set => SetValue(ShowsDividerProperty, value);
    }

    /// <summary>Gets the opacity of the line: fully drawn, or invisible while it keeps its room.</summary>
    public double DividerOpacity => ShowsDivider ? 1 : 0;

    /// <summary>Gets or sets the text of the optional action on the right.</summary>
    public string? ActionText
    {
        get => (string?)GetValue(ActionTextProperty);
        set => SetValue(ActionTextProperty, value);
    }

    /// <summary>Gets or sets the command of the optional action on the right.</summary>
    public ICommand? ActionCommand
    {
        get => (ICommand?)GetValue(ActionCommandProperty);
        set => SetValue(ActionCommandProperty, value);
    }

    /// <summary>Gets a value indicating whether the action is shown, i.e. it has a text and a command.</summary>
    public bool HasAction => !string.IsNullOrWhiteSpace(ActionText) && ActionCommand is not null;

    private static void OnActionChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((SectionHeaderView)bindable).OnPropertyChanged(nameof(HasAction));
}
