using System.Windows.Input;
using Erinnerfant.Resources;

namespace Erinnerfant.Controls;

/// <summary>
/// Compact microphone icon placed at the trailing edge of a text input. Its implicit style highlights
/// the button while <see cref="IsListening"/> is <c>true</c>, so pages only bind the state.
/// The glyph is a <see cref="Label"/> inside a <see cref="Border"/>, which Android draws reliably on the first layout.
/// </summary>
public partial class MicrophoneIconButton : ContentView
{
    /// <summary>Identifies the <see cref="Text"/> property.</summary>
    public static readonly BindableProperty TextProperty =
        BindableProperty.Create(nameof(Text), typeof(string), typeof(MicrophoneIconButton), Icons.Microphone, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="TextColor"/> property.</summary>
    public static readonly BindableProperty TextColorProperty =
        BindableProperty.Create(nameof(TextColor), typeof(Color), typeof(MicrophoneIconButton), null, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="FontSize"/> property.</summary>
    public static readonly BindableProperty FontSizeProperty =
        BindableProperty.Create(nameof(FontSize), typeof(double), typeof(MicrophoneIconButton), 28d, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="FontAutoScalingEnabled"/> property.</summary>
    public static readonly BindableProperty FontAutoScalingEnabledProperty =
        BindableProperty.Create(nameof(FontAutoScalingEnabled), typeof(bool), typeof(MicrophoneIconButton), true, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="FillColor"/> property.</summary>
    public static readonly BindableProperty FillColorProperty =
        BindableProperty.Create(nameof(FillColor), typeof(Color), typeof(MicrophoneIconButton), Colors.Transparent, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="BorderColor"/> property.</summary>
    public static readonly BindableProperty BorderColorProperty =
        BindableProperty.Create(nameof(BorderColor), typeof(Color), typeof(MicrophoneIconButton), Colors.Transparent, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="BorderWidth"/> property.</summary>
    public static readonly BindableProperty BorderWidthProperty =
        BindableProperty.Create(nameof(BorderWidth), typeof(double), typeof(MicrophoneIconButton), 0d, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="CornerRadius"/> property.</summary>
    public static readonly BindableProperty CornerRadiusProperty =
        BindableProperty.Create(nameof(CornerRadius), typeof(double), typeof(MicrophoneIconButton), 24d, propertyChanged: OnVisualPropertyChanged);

    /// <summary>Identifies the <see cref="Command"/> property.</summary>
    public static readonly BindableProperty CommandProperty =
        BindableProperty.Create(nameof(Command), typeof(ICommand), typeof(MicrophoneIconButton));

    /// <summary>Identifies the <see cref="IsListening"/> property.</summary>
    public static readonly BindableProperty IsListeningProperty =
        BindableProperty.Create(nameof(IsListening), typeof(bool), typeof(MicrophoneIconButton), false);

    private readonly TapGestureRecognizer _tap = new();
    private bool _isInitialized;

    /// <summary>
    /// Initializes a new instance of the <see cref="MicrophoneIconButton"/> class.
    /// </summary>
    public MicrophoneIconButton()
    {
        InitializeComponent();
        _isInitialized = true;
        _tap.Tapped += OnTapped;
        GestureRecognizers.Add(_tap);
        ApplyVisuals();
    }

    /// <summary>Gets or sets the icon glyph shown in the circle; defaults to the microphone.</summary>
    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    /// <summary>Gets or sets the color of the icon glyph.</summary>
    public Color? TextColor
    {
        get => (Color?)GetValue(TextColorProperty);
        set => SetValue(TextColorProperty, value);
    }

    /// <summary>Gets or sets the size of the icon glyph.</summary>
    public double FontSize
    {
        get => (double)GetValue(FontSizeProperty);
        set => SetValue(FontSizeProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether the glyph follows the system font scale.</summary>
    public bool FontAutoScalingEnabled
    {
        get => (bool)GetValue(FontAutoScalingEnabledProperty);
        set => SetValue(FontAutoScalingEnabledProperty, value);
    }

    /// <summary>Gets or sets the fill of the circle.</summary>
    public Color FillColor
    {
        get => (Color)GetValue(FillColorProperty);
        set => SetValue(FillColorProperty, value);
    }

    /// <summary>Gets or sets the outline color of the circle.</summary>
    public Color BorderColor
    {
        get => (Color)GetValue(BorderColorProperty);
        set => SetValue(BorderColorProperty, value);
    }

    /// <summary>Gets or sets the outline thickness of the circle.</summary>
    public double BorderWidth
    {
        get => (double)GetValue(BorderWidthProperty);
        set => SetValue(BorderWidthProperty, value);
    }

    /// <summary>Gets or sets the corner radius of the circle.</summary>
    public double CornerRadius
    {
        get => (double)GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    /// <summary>Gets or sets the command run on a tap.</summary>
    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    /// <summary>Gets or sets a value indicating whether speech input is currently listening.</summary>
    public bool IsListening
    {
        get => (bool)GetValue(IsListeningProperty);
        set => SetValue(IsListeningProperty, value);
    }

    private static void OnVisualPropertyChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((MicrophoneIconButton)bindable).ApplyVisuals();

    private void ApplyVisuals()
    {
        // The implicit style is applied by the VisualElement base constructor, before InitializeComponent has
        // created the circle and the glyph. The constructor applies the visuals once they exist.
        if (!_isInitialized)
        {
            return;
        }

        GlyphLabel.Text = string.IsNullOrEmpty(Text) ? Icons.Microphone : Text;
        GlyphLabel.TextColor = TextColor;
        GlyphLabel.FontSize = FontSize;
        GlyphLabel.FontAutoScalingEnabled = FontAutoScalingEnabled;
        Circle.BackgroundColor = FillColor;
        Circle.Stroke = new SolidColorBrush(BorderColor);
        Circle.StrokeThickness = BorderWidth;
        CircleShape.CornerRadius = new CornerRadius(CornerRadius);
    }

    private void OnTapped(object? sender, TappedEventArgs e)
    {
        if (IsEnabled && Command?.CanExecute(null) == true)
        {
            Command.Execute(null);
        }
    }
}
