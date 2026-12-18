using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// Shared game frame in the "One Eli Stil" (issue #136, docs/DESIGN.md §13): fixed-height header, game area, optional
/// footer and the help and pause overlays. The header height depends only on the text size.
/// </summary>
[ContentProperty(nameof(GameContent))]
public partial class GameScaffoldView : ContentView
{
    /// <summary>Identifies the <see cref="Scaffold"/> property.</summary>
    public static readonly BindableProperty ScaffoldProperty = BindableProperty.Create(
        nameof(Scaffold), typeof(GameScaffoldViewModel), typeof(GameScaffoldView), propertyChanged: OnScaffoldChanged);

    /// <summary>Identifies the <see cref="GameContent"/> property.</summary>
    public static readonly BindableProperty GameContentProperty = BindableProperty.Create(
        nameof(GameContent), typeof(View), typeof(GameScaffoldView), propertyChanged: OnGameContentChanged);

    /// <summary>Identifies the <see cref="FooterContent"/> property.</summary>
    public static readonly BindableProperty FooterContentProperty = BindableProperty.Create(
        nameof(FooterContent), typeof(View), typeof(GameScaffoldView), propertyChanged: OnFooterContentChanged);

    /// <summary>Identifies the <see cref="BackgroundContent"/> property.</summary>
    public static readonly BindableProperty BackgroundContentProperty = BindableProperty.Create(
        nameof(BackgroundContent), typeof(View), typeof(GameScaffoldView), propertyChanged: OnBackgroundContentChanged);

    /// <summary>Identifies the <see cref="HeaderHeight"/> property.</summary>
    public static readonly BindableProperty HeaderHeightProperty = BindableProperty.Create(
        nameof(HeaderHeight), typeof(double), typeof(GameScaffoldView), 64d);

    private ISettingsService? _settings;

    /// <summary>Initializes a new instance of the <see cref="GameScaffoldView"/> class.</summary>
    public GameScaffoldView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>Gets or sets the scaffold state of the game.</summary>
    public GameScaffoldViewModel? Scaffold
    {
        get => (GameScaffoldViewModel?)GetValue(ScaffoldProperty);
        set => SetValue(ScaffoldProperty, value);
    }

    /// <summary>Gets or sets the game area.</summary>
    public View? GameContent
    {
        get => (View?)GetValue(GameContentProperty);
        set => SetValue(GameContentProperty, value);
    }

    /// <summary>Gets or sets the game's own footer actions, or <c>null</c> if the game has none.</summary>
    public View? FooterContent
    {
        get => (View?)GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    /// <summary>Gets or sets the decorative background behind the frame.</summary>
    public View? BackgroundContent
    {
        get => (View?)GetValue(BackgroundContentProperty);
        set => SetValue(BackgroundContentProperty, value);
    }

    /// <summary>Gets the header height in dp for the current text size.</summary>
    public double HeaderHeight
    {
        get => (double)GetValue(HeaderHeightProperty);
        private set => SetValue(HeaderHeightProperty, value);
    }

    /// <summary>Returns the fixed header height for a text size (docs/DESIGN.md 13.2).</summary>
    public static double HeaderHeightFor(TextScale scale) => scale switch
    {
        TextScale.Large => 72d,
        TextScale.ExtraLarge => 80d,
        _ => 64d
    };

    private static void OnScaffoldChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var view = (GameScaffoldView)bindable;
        // Only the scaffold's own parts get the scaffold state; the game area and the game's footer keep the game.
        foreach (var part in new Element[] { view.Header, view.ExitActions, view.HelpOverlay, view.PauseOverlay })
        {
            part.BindingContext = newValue;
        }
    }

    private static void OnGameContentChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((GameScaffoldView)bindable).GameAreaHost.Content = (View?)newValue;

    private static void OnFooterContentChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((GameScaffoldView)bindable).FooterHost.Content = (View?)newValue;

    private static void OnBackgroundContentChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        ((GameScaffoldView)bindable).BackgroundHost.Content = (View?)newValue;

    private void OnLoaded(object? sender, EventArgs e)
    {
        _settings ??= Handler?.MauiContext?.Services.GetService<ISettingsService>();
        if (_settings is not null)
        {
            _settings.Changed -= OnSettingsChanged;
            _settings.Changed += OnSettingsChanged;
            HeaderHeight = HeaderHeightFor(_settings.Current.TextScale);
        }
    }

    private void OnUnloaded(object? sender, EventArgs e)
    {
        if (_settings is not null)
        {
            _settings.Changed -= OnSettingsChanged;
        }
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) =>
        Dispatcher.Dispatch(() => HeaderHeight = HeaderHeightFor(settings.TextScale));
}
