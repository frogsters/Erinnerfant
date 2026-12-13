using System.Windows.Input;

namespace Erinnerfant.Controls;

/// <summary>
/// The fold-out row of the diary, shared by the places list (issue #77): only the title is shown until a tap folds out
/// <see cref="Details"/>. Optional tint and icon color let a list color its rows by kind.
/// </summary>
public partial class ExpandableRowView : ContentView
{
    /// <summary>Identifies the <see cref="Glyph"/> property.</summary>
    public static readonly BindableProperty GlyphProperty = Create(nameof(Glyph), typeof(string), null);

    /// <summary>Identifies the <see cref="GlyphColor"/> property.</summary>
    public static readonly BindableProperty GlyphColorProperty = Create(nameof(GlyphColor), typeof(Color), null);

    /// <summary>Identifies the <see cref="AccessibleName"/> property.</summary>
    public static readonly BindableProperty AccessibleNameProperty = BindableProperty.Create(nameof(AccessibleName), typeof(string), typeof(ExpandableRowView));

    /// <summary>Identifies the <see cref="AccessibleHint"/> property.</summary>
    public static readonly BindableProperty AccessibleHintProperty = BindableProperty.Create(nameof(AccessibleHint), typeof(string), typeof(ExpandableRowView));

    /// <summary>Identifies the <see cref="Caption"/> property.</summary>
    public static readonly BindableProperty CaptionProperty = Create(nameof(Caption), typeof(string), null);

    /// <summary>Identifies the <see cref="Title"/> property.</summary>
    public static readonly BindableProperty TitleProperty = Create(nameof(Title), typeof(string), null);

    /// <summary>Identifies the <see cref="Tint"/> property.</summary>
    public static readonly BindableProperty TintProperty = Create(nameof(Tint), typeof(Color), null);

    /// <summary>Identifies the <see cref="IsExpanded"/> property.</summary>
    public static readonly BindableProperty IsExpandedProperty = Create(nameof(IsExpanded), typeof(bool), false);

    /// <summary>Identifies the <see cref="CanExpand"/> property.</summary>
    public static readonly BindableProperty CanExpandProperty = Create(nameof(CanExpand), typeof(bool), true);

    /// <summary>Identifies the <see cref="ToggleCommand"/> property.</summary>
    public static readonly BindableProperty ToggleCommandProperty = Create(nameof(ToggleCommand), typeof(ICommand), null);

    /// <summary>Identifies the <see cref="Indicator"/> property.</summary>
    public static readonly BindableProperty IndicatorProperty = Create(nameof(Indicator), typeof(View), null);

    /// <summary>Identifies the <see cref="Details"/> property.</summary>
    public static readonly BindableProperty DetailsProperty = Create(nameof(Details), typeof(View), null);

    /// <summary>
    /// Initializes a new instance of the <see cref="ExpandableRowView"/> class.
    /// </summary>
    public ExpandableRowView()
    {
        InitializeComponent();
        Refresh();
    }

    /// <summary>Gets or sets the name screen readers announce for the whole row.</summary>
    public string? AccessibleName
    {
        get => (string?)GetValue(AccessibleNameProperty);
        set => SetValue(AccessibleNameProperty, value);
    }

    /// <summary>Gets or sets the hint screen readers announce for a tap on the row.</summary>
    public string? AccessibleHint
    {
        get => (string?)GetValue(AccessibleHintProperty);
        set => SetValue(AccessibleHintProperty, value);
    }

    /// <summary>Gets or sets the icon glyph.</summary>
    public string? Glyph
    {
        get => (string?)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    /// <summary>Gets or sets the icon color; the style's color when <c>null</c>.</summary>
    public Color? GlyphColor
    {
        get => (Color?)GetValue(GlyphColorProperty);
        set => SetValue(GlyphColorProperty, value);
    }

    /// <summary>Gets or sets the small line above the title, e.g. a time; hidden when empty.</summary>
    public string? Caption
    {
        get => (string?)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    /// <summary>Gets or sets the one-line title.</summary>
    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the background tint; the card style when <c>null</c>.</summary>
    public Color? Tint
    {
        get => (Color?)GetValue(TintProperty);
        set => SetValue(TintProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the details are folded out.</summary>
    public bool IsExpanded
    {
        get => (bool)GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the row can fold out; hides the chevron otherwise.</summary>
    public bool CanExpand
    {
        get => (bool)GetValue(CanExpandProperty);
        set => SetValue(CanExpandProperty, value);
    }

    /// <summary>Gets or sets the command run on a tap, which toggles <see cref="IsExpanded"/> in the view model.</summary>
    public ICommand? ToggleCommand
    {
        get => (ICommand?)GetValue(ToggleCommandProperty);
        set => SetValue(ToggleCommandProperty, value);
    }

    /// <summary>Gets or sets optional small indicators beside the chevron.</summary>
    public View? Indicator
    {
        get => (View?)GetValue(IndicatorProperty);
        set => SetValue(IndicatorProperty, value);
    }

    /// <summary>Gets or sets the content folded out beneath the title.</summary>
    public View? Details
    {
        get => (View?)GetValue(DetailsProperty);
        set => SetValue(DetailsProperty, value);
    }

    private static BindableProperty Create(string name, Type type, object? defaultValue) =>
        BindableProperty.Create(name, type, typeof(ExpandableRowView), defaultValue, propertyChanged: OnChanged);

    private static void OnChanged(BindableObject bindable, object oldValue, object newValue) => ((ExpandableRowView)bindable).Refresh();

    private void Refresh()
    {
        if (RowBorder is null)
        {
            return;
        }

        GlyphLabel.Text = Glyph;
        GlyphLabel.IsVisible = !string.IsNullOrEmpty(Glyph);
        if (GlyphColor is { } glyphColor)
        {
            GlyphLabel.TextColor = glyphColor;
        }
        else
        {
            GlyphLabel.ClearValue(Label.TextColorProperty);
        }

        CaptionLabel.Text = Caption;
        CaptionLabel.IsVisible = !string.IsNullOrEmpty(Caption);
        TitleLabel.Text = Title;
        if (Tint is { } tint)
        {
            RowBorder.BackgroundColor = tint;
            RowBorder.StrokeThickness = 0;
        }
        else
        {
            RowBorder.ClearValue(VisualElement.BackgroundColorProperty);
            RowBorder.ClearValue(Border.StrokeThicknessProperty);
        }

        RowTap.Command = ToggleCommand;
        ChevronLabel.IsVisible = CanExpand;
        ChevronLabel.Rotation = IsExpanded ? 180 : 0;
        IndicatorHost.Content = Indicator;
        DetailsHost.Content = Details;
        DetailsHost.IsVisible = IsExpanded && Details is not null;
    }
}
