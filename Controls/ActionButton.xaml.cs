using System.Windows.Input;
using Erinnerfant.Models;
using Microsoft.Maui.Controls.Shapes;

namespace Erinnerfant.Controls;

/// <summary>
/// Reusable action button supporting the three <see cref="ButtonPresentation"/> modes (docs/DESIGN.md, issue #134).
/// </summary>
public partial class ActionButton : ContentView
{
    /// <summary>Backing store for <see cref="Icon"/>.</summary>
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(ActionButton), string.Empty);

    /// <summary>Backing store for <see cref="Label"/>.</summary>
    public static readonly BindableProperty LabelProperty = BindableProperty.Create(
        nameof(Label), typeof(string), typeof(ActionButton), string.Empty,
        propertyChanged: (b, _, _) => ((ActionButton)b).RefreshVisuals());

    /// <summary>Backing store for <see cref="Presentation"/>.</summary>
    public static readonly BindableProperty PresentationProperty = BindableProperty.Create(
        nameof(Presentation), typeof(ButtonPresentation), typeof(ActionButton), ButtonPresentation.IconWithLabel,
        propertyChanged: (b, _, _) => ((ActionButton)b).RefreshVisuals());

    /// <summary>Backing store for <see cref="AlwaysShowLabel"/>.</summary>
    public static readonly BindableProperty AlwaysShowLabelProperty = BindableProperty.Create(
        nameof(AlwaysShowLabel), typeof(bool), typeof(ActionButton), false,
        propertyChanged: (b, _, _) => ((ActionButton)b).RefreshVisuals());

    /// <summary>Backing store for <see cref="IsToggled"/>.</summary>
    public static readonly BindableProperty IsToggledProperty = BindableProperty.Create(
        nameof(IsToggled), typeof(bool), typeof(ActionButton), false,
        propertyChanged: (b, _, _) => ((ActionButton)b).RefreshVisuals());

    /// <summary>Backing store for <see cref="ButtonColor"/>.</summary>
    public static readonly BindableProperty ButtonColorProperty = BindableProperty.Create(
        nameof(ButtonColor), typeof(Color), typeof(ActionButton), null,
        propertyChanged: (b, _, _) => ((ActionButton)b).RefreshVisuals());

    /// <summary>Backing store for <see cref="Command"/>.</summary>
    public static readonly BindableProperty CommandProperty = BindableProperty.Create(
        nameof(Command), typeof(ICommand), typeof(ActionButton));

    /// <summary>Backing store for <see cref="CommandParameter"/>.</summary>
    public static readonly BindableProperty CommandParameterProperty = BindableProperty.Create(
        nameof(CommandParameter), typeof(object), typeof(ActionButton));

    /// <summary>Backing store for <see cref="AccessibleName"/>.</summary>
    public static readonly BindableProperty AccessibleNameProperty = BindableProperty.Create(
        nameof(AccessibleName), typeof(string), typeof(ActionButton), null,
        propertyChanged: (b, _, _) => ((ActionButton)b).OnPropertyChanged(nameof(EffectiveAccessibleName)));

    /// <summary>Initializes a new instance of the <see cref="ActionButton"/> class.</summary>
    public ActionButton()
    {
        InitializeComponent();
        RefreshVisuals();
    }

    /// <summary>Gets or sets the Material icon glyph.</summary>
    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Gets or sets the short button caption.</summary>
    public string Label
    {
        get => (string)GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <summary>Gets or sets the active <see cref="ButtonPresentation"/> mode.</summary>
    public ButtonPresentation Presentation
    {
        get => (ButtonPresentation)GetValue(PresentationProperty);
        set => SetValue(PresentationProperty, value);
    }

    /// <summary>Gets or sets whether this button keeps its round icon + label in every presentation mode (e.g. answer/hang-up).</summary>
    public bool AlwaysShowLabel
    {
        get => (bool)GetValue(AlwaysShowLabelProperty);
        set => SetValue(AlwaysShowLabelProperty, value);
    }

    /// <summary>Gets or sets whether the toggle button is currently active.</summary>
    public bool IsToggled
    {
        get => (bool)GetValue(IsToggledProperty);
        set => SetValue(IsToggledProperty, value);
    }

    /// <summary>Gets or sets an explicit fill color (e.g. green for answer, red for hang up).</summary>
    public Color? ButtonColor
    {
        get => (Color?)GetValue(ButtonColorProperty);
        set => SetValue(ButtonColorProperty, value);
    }

    /// <summary>Gets or sets the command invoked when tapped.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets the optional parameter passed to <see cref="Command"/>.</summary>
    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    /// <summary>Gets or sets an explicit accessible description.</summary>
    public string? AccessibleName
    {
        get => (string?)GetValue(AccessibleNameProperty);
        set => SetValue(AccessibleNameProperty, value);
    }

    /// <summary>Gets the accessible name falling back to <see cref="Label"/>.</summary>
    public string EffectiveAccessibleName => string.IsNullOrWhiteSpace(AccessibleName) ? Label : AccessibleName;

    /// <summary>Gets a value indicating whether the text-only layout is shown.</summary>
    public bool ShowTextOnlyLayout => !AlwaysShowLabel && Presentation == ButtonPresentation.TextOnly;

    /// <summary>Gets a value indicating whether the round icon layout is shown.</summary>
    public bool ShowIconLayout => !ShowTextOnlyLayout;

    /// <summary>Gets a value indicating whether the caption under the round icon is shown.</summary>
    public bool ShowLabelUnderIcon => !string.IsNullOrWhiteSpace(Label);

    /// <summary>Gets the round icon container diameter.</summary>
    public double CircleDiameter => AlwaysShowLabel
        ? 80
        : Presentation == ButtonPresentation.LargeIconWithLabel ? 72 : 64;

    /// <summary>Gets the icon glyph size.</summary>
    public double IconFontSize => AlwaysShowLabel
        ? 36
        : Presentation == ButtonPresentation.LargeIconWithLabel ? 32 : 28;

    /// <summary>Gets the caption font size below the round icon.</summary>
    public double LabelFontSize => Presentation == ButtonPresentation.LargeIconWithLabel ? 16 : 14;

    /// <summary>Gets the circular shape for the icon button.</summary>
    public RoundRectangle CircleShape { get; private set; } = new() { CornerRadius = new CornerRadius(32) };

    /// <summary>Gets the resolved fill color.</summary>
    public Color EffectiveFillColor { get; private set; } = Colors.Transparent;

    /// <summary>Gets the resolved icon/text color.</summary>
    public Color EffectiveForegroundColor { get; private set; } = Colors.Black;

    private void RefreshVisuals()
    {
        CircleShape = new RoundRectangle { CornerRadius = new CornerRadius(CircleDiameter / 2.0) };
        if (ButtonColor is not null)
        {
            EffectiveFillColor = ButtonColor;
            EffectiveForegroundColor = Colors.White;
        }
        else if (IsToggled)
        {
            EffectiveFillColor = ResolveColor("Primary", Color.FromArgb("#1565C0"));
            EffectiveForegroundColor = ResolveColor("OnPrimary", Colors.White);
        }
        else
        {
            EffectiveFillColor = ResolveColor("FocusBackground", Color.FromArgb("#E8EEF5"));
            EffectiveForegroundColor = ResolveColor("OnSurface", Color.FromArgb("#111111"));
        }

        OnPropertyChanged(nameof(EffectiveAccessibleName));
        OnPropertyChanged(nameof(ShowTextOnlyLayout));
        OnPropertyChanged(nameof(ShowIconLayout));
        OnPropertyChanged(nameof(ShowLabelUnderIcon));
        OnPropertyChanged(nameof(CircleDiameter));
        OnPropertyChanged(nameof(IconFontSize));
        OnPropertyChanged(nameof(LabelFontSize));
        OnPropertyChanged(nameof(CircleShape));
        OnPropertyChanged(nameof(EffectiveFillColor));
        OnPropertyChanged(nameof(EffectiveForegroundColor));
    }

    private static Color ResolveColor(string key, Color fallback) =>
        Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : fallback;
}
