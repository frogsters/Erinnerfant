using Erinnerfant.Services.Phone;
using Microsoft.Maui.Controls.Shapes;

namespace Erinnerfant.Controls;

/// <summary>
/// Circular contact avatar showing a photo, initials on a calm color, or a person silhouette (docs/DESIGN.md, issue #134).
/// </summary>
public partial class AvatarView : ContentView
{
    private static readonly Color[] CalmColors =
    {
        Color.FromArgb("#2F6B8F"),
        Color.FromArgb("#3E7B58"),
        Color.FromArgb("#7A5C8D"),
        Color.FromArgb("#8C5A3C"),
        Color.FromArgb("#4B6B7C"),
        Color.FromArgb("#6B6E3B")
    };

    /// <summary>Backing store for <see cref="PhotoUri"/>.</summary>
    public static readonly BindableProperty PhotoUriProperty = BindableProperty.Create(
        nameof(PhotoUri), typeof(string), typeof(AvatarView), null,
        propertyChanged: (b, _, _) => ((AvatarView)b).RefreshState());

    /// <summary>Backing store for <see cref="DisplayName"/>.</summary>
    public static readonly BindableProperty DisplayNameProperty = BindableProperty.Create(
        nameof(DisplayName), typeof(string), typeof(AvatarView), null,
        propertyChanged: (b, _, _) => ((AvatarView)b).RefreshState());

    /// <summary>Backing store for <see cref="AvatarSize"/>.</summary>
    public static readonly BindableProperty AvatarSizeProperty = BindableProperty.Create(
        nameof(AvatarSize), typeof(double), typeof(AvatarView), 72d,
        propertyChanged: (b, _, _) => ((AvatarView)b).RefreshSize());

    /// <summary>Initializes a new instance of the <see cref="AvatarView"/> class.</summary>
    public AvatarView()
    {
        InitializeComponent();
        RefreshSize();
        RefreshState();
    }

    /// <summary>Gets or sets the contact photo URI or file path.</summary>
    public string? PhotoUri
    {
        get => (string?)GetValue(PhotoUriProperty);
        set => SetValue(PhotoUriProperty, value);
    }

    /// <summary>Gets or sets the contact display name used for initials and fallback color.</summary>
    public string? DisplayName
    {
        get => (string?)GetValue(DisplayNameProperty);
        set => SetValue(DisplayNameProperty, value);
    }

    /// <summary>Gets or sets the diameter of the circular avatar in device-independent units.</summary>
    public double AvatarSize
    {
        get => (double)GetValue(AvatarSizeProperty);
        set => SetValue(AvatarSizeProperty, value);
    }

    /// <summary>Gets the rounded shape matching <see cref="AvatarSize"/>.</summary>
    public RoundRectangle CircleShape { get; private set; } = new() { CornerRadius = new CornerRadius(36) };

    /// <summary>Gets the computed initials, if any.</summary>
    public string Initials { get; private set; } = string.Empty;

    /// <summary>Gets a value indicating whether a contact photo is set.</summary>
    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoUri);

    /// <summary>Gets a value indicating whether initials should be shown.</summary>
    public bool ShowInitials => !HasPhoto && !string.IsNullOrEmpty(Initials);

    /// <summary>Gets a value indicating whether the person silhouette should be shown.</summary>
    public bool ShowSilhouette => !HasPhoto && string.IsNullOrEmpty(Initials);

    /// <summary>Gets the calm fallback background color.</summary>
    public Color FallbackBackgroundColor { get; private set; } = CalmColors[0];

    /// <summary>Gets the font size for the initials.</summary>
    public double InitialsFontSize => Math.Max(18, AvatarSize * 0.36);

    /// <summary>Gets the font size for the fallback person silhouette.</summary>
    public double IconFontSize => Math.Max(22, AvatarSize * 0.48);

    private void RefreshSize()
    {
        CircleShape = new RoundRectangle { CornerRadius = new CornerRadius(AvatarSize / 2.0) };
        OnPropertyChanged(nameof(CircleShape));
        OnPropertyChanged(nameof(InitialsFontSize));
        OnPropertyChanged(nameof(IconFontSize));
    }

    private void RefreshState()
    {
        Initials = AvatarInitials.FromName(DisplayName) ?? string.Empty;
        FallbackBackgroundColor = string.IsNullOrEmpty(Initials)
            ? Color.FromArgb("#607D8B")
            : CalmColors[AvatarInitials.PaletteIndex(DisplayName, CalmColors.Length)];
        OnPropertyChanged(nameof(Initials));
        OnPropertyChanged(nameof(HasPhoto));
        OnPropertyChanged(nameof(ShowInitials));
        OnPropertyChanged(nameof(ShowSilhouette));
        OnPropertyChanged(nameof(FallbackBackgroundColor));
    }
}
