using System.Windows.Input;
using Erinnerfant.Resources;

namespace Erinnerfant.Controls;

/// <summary>
/// Full-width status banner for important live states such as an ongoing call (docs/DESIGN.md, issue #134).
/// </summary>
public partial class StatusBannerView : ContentView
{
    /// <summary>Backing store for <see cref="Icon"/>.</summary>
    public static readonly BindableProperty IconProperty = BindableProperty.Create(
        nameof(Icon), typeof(string), typeof(StatusBannerView), Icons.Call);

    /// <summary>Backing store for <see cref="Title"/>.</summary>
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(
        nameof(Title), typeof(string), typeof(StatusBannerView), string.Empty);

    /// <summary>Backing store for <see cref="Subtitle"/>.</summary>
    public static readonly BindableProperty SubtitleProperty = BindableProperty.Create(
        nameof(Subtitle), typeof(string), typeof(StatusBannerView), string.Empty,
        propertyChanged: (b, _, _) => ((StatusBannerView)b).OnPropertyChanged(nameof(HasSubtitle)));

    /// <summary>Backing store for <see cref="AccessibleDescription"/>.</summary>
    public static readonly BindableProperty AccessibleDescriptionProperty = BindableProperty.Create(
        nameof(AccessibleDescription), typeof(string), typeof(StatusBannerView), string.Empty);

    /// <summary>Backing store for <see cref="BannerBackgroundColor"/>.</summary>
    public static readonly BindableProperty BannerBackgroundColorProperty = BindableProperty.Create(
        nameof(BannerBackgroundColor), typeof(Color), typeof(StatusBannerView), Colors.Transparent);

    /// <summary>Backing store for <see cref="BannerForegroundColor"/>.</summary>
    public static readonly BindableProperty BannerForegroundColorProperty = BindableProperty.Create(
        nameof(BannerForegroundColor), typeof(Color), typeof(StatusBannerView), Colors.White);

    /// <summary>Backing store for <see cref="TapCommand"/>.</summary>
    public static readonly BindableProperty TapCommandProperty = BindableProperty.Create(
        nameof(TapCommand), typeof(ICommand), typeof(StatusBannerView));

    /// <summary>Initializes a new instance of the <see cref="StatusBannerView"/> class.</summary>
    public StatusBannerView()
    {
        InitializeComponent();
    }

    /// <summary>Gets or sets the Material icon glyph shown on the left.</summary>
    public string Icon
    {
        get => (string)GetValue(IconProperty);
        set => SetValue(IconProperty, value);
    }

    /// <summary>Gets or sets the primary banner headline.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>Gets or sets the secondary line below the headline.</summary>
    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    /// <summary>Gets a value indicating whether <see cref="Subtitle"/> is non-empty.</summary>
    public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

    /// <summary>Gets or sets the screen-reader description.</summary>
    public string AccessibleDescription
    {
        get => (string)GetValue(AccessibleDescriptionProperty);
        set => SetValue(AccessibleDescriptionProperty, value);
    }

    /// <summary>Gets or sets the fill color of the banner.</summary>
    public Color BannerBackgroundColor
    {
        get => (Color)GetValue(BannerBackgroundColorProperty);
        set => SetValue(BannerBackgroundColorProperty, value);
    }

    /// <summary>Gets or sets the text and icon color of the banner.</summary>
    public Color BannerForegroundColor
    {
        get => (Color)GetValue(BannerForegroundColorProperty);
        set => SetValue(BannerForegroundColorProperty, value);
    }

    /// <summary>Gets or sets the command run when the banner is tapped.</summary>
    public ICommand? TapCommand
    {
        get => (ICommand?)GetValue(TapCommandProperty);
        set => SetValue(TapCommandProperty, value);
    }
}
