using Erinnerfant.Models;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Controls;

/// <summary>
/// Shared game frame in the "One Eli Stil" (issue #136, docs/DESIGN.md §13): fixed-height header, game area, optional
/// footer and the help and pause overlays. The header height depends only on the text size.
/// </summary>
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

    /// <summary>Identifies the <see cref="ShowsFooter"/> property.</summary>
    public static readonly BindableProperty ShowsFooterProperty = BindableProperty.Create(
        nameof(ShowsFooter), typeof(bool), typeof(GameScaffoldView), false);

    private ISettingsService? _settings;
    private GameScaffoldViewModel? _boundScaffold;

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

    /// <summary>Gets a value indicating whether the footer takes space: it has visible game actions or exit actions.</summary>
    public bool ShowsFooter
    {
        get => (bool)GetValue(ShowsFooterProperty);
        private set => SetValue(ShowsFooterProperty, value);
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
        if (view._boundScaffold is not null)
        {
            view._boundScaffold.PropertyChanged -= view.OnScaffoldPropertyChanged;
        }

        view._boundScaffold = newValue as GameScaffoldViewModel;
        if (view._boundScaffold is not null)
        {
            view._boundScaffold.PropertyChanged += view.OnScaffoldPropertyChanged;
        }

        view.UpdateFooterVisibility();
        // Only the scaffold's own parts get the scaffold state; the game area and the game's footer keep the game.
        foreach (var part in new Element[] { view.Header, view.ExitActions, view.HelpOverlay, view.PauseOverlay })
        {
            part.BindingContext = newValue;
        }
    }

    private static void OnGameContentChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        SetHostContent(((GameScaffoldView)bindable).GameAreaHost, (View?)newValue);

    private static void OnFooterContentChanged(BindableObject bindable, object? oldValue, object? newValue)
    {
        var view = (GameScaffoldView)bindable;
        if (oldValue is View oldView)
        {
            oldView.PropertyChanged -= view.OnFooterContentPropertyChanged;
            oldView.ChildAdded -= view.OnFooterChildChanged;
            oldView.ChildRemoved -= view.OnFooterChildChanged;
        }

        SetHostContent(view.FooterHost, (View?)newValue);
        if (newValue is View newView)
        {
            newView.PropertyChanged += view.OnFooterContentPropertyChanged;
            newView.ChildAdded += view.OnFooterChildChanged;
            newView.ChildRemoved += view.OnFooterChildChanged;
        }

        view.UpdateFooterVisibility();
    }

    private static void OnBackgroundContentChanged(BindableObject bindable, object? oldValue, object? newValue) =>
        SetHostContent(((GameScaffoldView)bindable).BackgroundHost, (View?)newValue);

    /// <summary>Puts the given view into a host grid, replacing the previous content.</summary>
    private static void SetHostContent(Grid host, View? content)
    {
        host.Children.Clear();
        if (content is not null)
        {
            host.Children.Add(content);
        }
    }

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

    private void OnScaffoldPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is null or nameof(GameScaffoldViewModel.ShowsExitActionsInFooter))
        {
            UpdateFooterVisibility();
        }
    }

    private void OnFooterContentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is null or nameof(IsVisible))
        {
            UpdateFooterVisibility();
        }
    }

    private void OnFooterChildChanged(object? sender, ElementEventArgs e) => UpdateFooterVisibility();

    private void UpdateFooterVisibility()
    {
        var content = FooterContent;
        var hasGameActions = content is not null && content.IsVisible
            && (content is not Layout layout || layout.Children.OfType<View>().Any(child => child.IsVisible));
        ShowsFooter = hasGameActions || _boundScaffold?.ShowsExitActionsInFooter == true;
    }

    private void OnSettingsChanged(object? sender, AppSettings settings) =>
        Dispatcher.Dispatch(() => HeaderHeight = HeaderHeightFor(settings.TextScale));
}
