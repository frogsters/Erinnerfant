using System.ComponentModel;
using Erinnerfant.Controls;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Theming.Maui;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Start page (dashboard) of issue #29: the header with clock and weather that collapses while scrolling, the sticky
/// help strip, the Today panel with the task bar, contacts, places, lists and apps.
/// </summary>
/// <remarks>
/// The header and the help strip lie over the scroll view (issue #114). The content starts beneath them through the top
/// padding of <c>ContentStack</c>, which follows their height at the top of the page, so a collapsing header never
/// resizes the scroll view or moves the content.
/// </remarks>
public partial class MainPage : ContentPage
{
    private const string HeaderAnimationName = "DashboardHeader";
    private const uint HeaderAnimationMilliseconds = 220;
    private const uint ActionMenuAnimationMilliseconds = 180;
    private const double ActionMenuSlideOffset = 24;

    private readonly MainViewModel _viewModel;
    private readonly SceneGroundResourceService _sceneGround;
    private double _expandedHeaderHeight;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    public MainPage(MainViewModel viewModel, SceneGroundResourceService sceneGround)
    {
        InitializeComponent();
        _sceneGround = sceneGround;
        sceneGround.Initialize();
        _viewModel = viewModel;
        BindingContext = viewModel;
        ApplyAppearanceResources();

        // The page lives as long as the shell, so the subscriptions do not outlive it.
        viewModel.EmergencyHelp.PropertyChanged += OnEmergencyHelpChanged;
        viewModel.Appearance.PropertyChanged += OnAppearanceChanged;
        viewModel.Header.ModeChanged += OnHeaderModeChanged;
        viewModel.Header.PropertyChanged += OnHeaderChanged;
        viewModel.Tamagotchi.PropertyChanged += OnTamagotchiChanged;
        viewModel.Menus.PropertyChanged += OnMenusChanged;
        HeaderPanel.SizeChanged += OnStickyTopSizeChanged;
        CompactHeader.SizeChanged += OnStickyTopSizeChanged;
        HelpPanel.SizeChanged += OnStickyTopSizeChanged;
        StickyTop.SizeChanged += OnStickyTopSizeChanged;
    }

    private async void OnTrackingIconTapped(object? sender, TappedEventArgs e)
    {
        var indicator = _viewModel.TrackingIndicator;
        var message = indicator.HasModeText
            ? AppResources.TrackingInfoText + " " + indicator.ModeText + "."
            : AppResources.TrackingInfoText;
        try
        {
            await DisplayAlertAsync(AppResources.TrackingInfoTitle, message, AppResources.CommonClose);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    /// <inheritdoc />
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _ = _sceneGround.RefreshSceneAsync();
        _viewModel.Activate();
        await _viewModel.LoadCommand.ExecuteAsync(null);
        await Task.WhenAll(Mascot.PlayEntranceAsync(), _viewModel.GreetAsync());
    }

    /// <inheritdoc />
    protected override bool OnBackButtonPressed()
    {
        // The back button first closes the action sheet, a list opened in the overlay or the app drawer, as users expect
        // from a pop-up.
        if (_viewModel.Menus.IsOpen)
        {
            _viewModel.Menus.CloseCommand.Execute(null);
            return true;
        }

        if (_viewModel.Lists.IsOverlayOpen)
        {
            _viewModel.Lists.CloseOverlayCommand.Execute(null);
            return true;
        }

        if (_viewModel.Apps.IsDrawerOpen)
        {
            _viewModel.Apps.CloseDrawerCommand.Execute(null);
            return true;
        }

        return base.OnBackButtonPressed();
    }

    /// <inheritdoc />
    protected override void OnDisappearing()
    {
        Mascot.Stop();
        Visitors.Stop();
        _viewModel.Deactivate();
        base.OnDisappearing();
    }

    private async void OnTamagotchiChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The feed overview opens at the top of the content, right beneath the elephant.
        if (e.PropertyName == nameof(DashboardTamagotchiViewModel.IsFeedOpen) && _viewModel.Tamagotchi.IsFeedOpen)
        {
            await ContentScroll.ScrollToAsync(0, 0, _viewModel.Appearance.AnimationsEnabled);
        }
    }

    private async void OnMenusChanged(object? sender, PropertyChangedEventArgs e)
    {
        // The action sheet rises gently from the bottom unless the device or the simple view removes animations.
        if (e.PropertyName != nameof(WidgetActionMenuViewModel.IsOpen) || !_viewModel.Menus.IsOpen)
        {
            return;
        }

        ActionMenuSheet.AbortAnimation("FadeTo");
        ActionMenuSheet.AbortAnimation("TranslateTo");
        if (!_viewModel.Appearance.AnimationsEnabled)
        {
            ActionMenuSheet.Opacity = 1;
            ActionMenuSheet.TranslationY = 0;
            return;
        }

        ActionMenuSheet.Opacity = 0;
        ActionMenuSheet.TranslationY = ActionMenuSlideOffset;
        await Task.WhenAll(
            ActionMenuSheet.FadeToAsync(1, ActionMenuAnimationMilliseconds, Easing.CubicOut),
            ActionMenuSheet.TranslateToAsync(0, 0, ActionMenuAnimationMilliseconds, Easing.CubicOut));
    }

    private void OnContentScrolled(object? sender, ScrolledEventArgs e) => _viewModel.Header.UpdateScroll(e.ScrollY);

    private void OnAppearanceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DashboardAppearanceViewModel.Appearance))
        {
            ApplyAppearanceResources();
        }
    }

    private void ApplyAppearanceResources()
    {
        var mode = _viewModel.Appearance.InteractionMode;
        Resources[DashboardResourceKeys.ShowDecorations] = _viewModel.Appearance.ShowDecorations;
        Resources[DashboardResourceKeys.ShowContactNames] = _viewModel.Appearance.ShowContactNames;
        Resources[DashboardResourceKeys.InteractionMode] = mode;
        Resources[DashboardResourceKeys.ContactHint] = InteractionHints.Contact(mode);
        Resources[DashboardResourceKeys.PlaceHint] = InteractionHints.Place(mode);
    }

    private double CompactHeaderHeight => CompactHeader.Height + HeaderPanel.Padding.VerticalThickness;

    private void OnStickyTopSizeChanged(object? sender, EventArgs e)
    {
        // Remembers the natural height of the large header, the target when it expands again.
        if (_viewModel.Header.IsExpanded && HeaderPanel.HeightRequest < 0 && !HeaderPanel.AnimationIsRunning(HeaderAnimationName))
        {
            _expandedHeaderHeight = HeaderPanel.Height;
        }

        UpdateContentInset();
    }

    private void OnHeaderChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DashboardHeaderViewModel.IsExpandedAtTop))
        {
            UpdateContentInset();
        }
    }

    /// <summary>
    /// Lets the content start beneath the header and the help strip as they rest at the top of the page and tells the
    /// header how much height it gives up when it collapses.
    /// </summary>
    private void UpdateContentInset()
    {
        if (CompactHeader.Height <= 0)
        {
            return;
        }

        var compactHeight = CompactHeaderHeight;
        var expandedAtTop = _viewModel.Header.IsExpandedAtTop && _expandedHeaderHeight > 0;
        var headerHeight = expandedAtTop ? _expandedHeaderHeight : compactHeight;
        var helpHeight = HelpPanel.IsVisible ? Math.Max(0, HelpPanel.Height) : 0;
        var inset = headerHeight + helpHeight;

        if (Math.Abs(ContentStack.Padding.Top - inset) > 0.5)
        {
            ContentStack.Padding = new Thickness(0, inset, 0, 0);
        }

        _viewModel.Header.UpdateCollapseDistance(expandedAtTop ? Math.Max(0, _expandedHeaderHeight - compactHeight) : 0);
    }

    private void OnHeaderModeChanged(object? sender, DashboardHeaderMode mode)
    {
        var expand = mode == DashboardHeaderMode.Expanded;
        var targetHeight = expand ? _expandedHeaderHeight : CompactHeaderHeight;
        var startHeight = HeaderPanel.Height;

        HeaderPanel.AbortAnimation(HeaderAnimationName);
        if (!_viewModel.Appearance.AnimationsEnabled || startHeight <= 0 || targetHeight <= 0)
        {
            SetHeaderFinalState(expand, targetHeight);
            return;
        }

        var animation = new Animation
        {
            { 0, 1, new Animation(v => HeaderPanel.HeightRequest = v, startHeight, targetHeight, Easing.CubicOut) },
            { 0, 1, new Animation(v => ExpandedHeader.Opacity = v, ExpandedHeader.Opacity, expand ? 1 : 0, Easing.CubicOut) },
            { 0, 1, new Animation(v => CompactHeader.Opacity = v, CompactHeader.Opacity, expand ? 0 : 1, Easing.CubicOut) }
        };
        animation.Commit(
            HeaderPanel,
            HeaderAnimationName,
            length: HeaderAnimationMilliseconds,
            finished: (_, cancelled) =>
            {
                if (!cancelled)
                {
                    SetHeaderFinalState(expand, targetHeight);
                }
            });
    }

    private void SetHeaderFinalState(bool expanded, double compactHeight)
    {
        // Expanded, the header takes its natural height again so text size changes still fit.
        HeaderPanel.HeightRequest = expanded || compactHeight <= 0 ? -1 : compactHeight;
        ExpandedHeader.Opacity = expanded ? 1 : 0;
        CompactHeader.Opacity = expanded ? 0 : 1;
    }

    /// <summary>Reads the countdown start and the confirmation aloud, as they appear without the senior moving focus.</summary>
    private void OnEmergencyHelpChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not EmergencyHelpViewModel help)
        {
            return;
        }

        var announcement = e.PropertyName switch
        {
            nameof(EmergencyHelpViewModel.State) when help.IsCountingDown => help.CountdownText,
            nameof(EmergencyHelpViewModel.ConfirmationText) => help.ConfirmationText,
            _ => null
        };

        if (!string.IsNullOrEmpty(announcement))
        {
            SemanticScreenReader.Default.Announce(announcement);
        }
    }
}
