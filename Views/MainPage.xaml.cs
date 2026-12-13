using System.ComponentModel;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Views;

/// <summary>
/// Start page (dashboard) of issue #29: the header with clock and weather that collapses while scrolling, the sticky
/// help strip, the stacked hints, contacts, places and the Today panel.
/// </summary>
public partial class MainPage : ContentPage
{
    /// <summary>Resource key telling item templates whether pictures and gradients are drawn.</summary>
    private const string ShowDecorationsKey = "DashboardShowDecorations";

    /// <summary>Resource key telling the three-dot buttons whether they are shown (issue #42).</summary>
    private const string ShowMoreButtonsKey = "DashboardShowMoreButtons";

    /// <summary>Resource key telling the contact grid whether the names are shown beneath the pictures (issue #42).</summary>
    private const string ShowContactNamesKey = "DashboardShowContactNames";

    private const string HeaderAnimationName = "DashboardHeader";
    private const uint HeaderAnimationMilliseconds = 220;
    private const uint NoticeAnimationMilliseconds = 260;
    private const double NoticeSlideOffset = -16;
    private const uint ActionMenuAnimationMilliseconds = 180;
    private const double ActionMenuSlideOffset = 24;

    private readonly MainViewModel _viewModel;
    private double _expandedHeaderHeight;

    /// <summary>
    /// Initializes a new instance of the <see cref="MainPage"/> class.
    /// </summary>
    public MainPage(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        BindingContext = viewModel;
        ApplyAppearanceResources();

        // The page lives as long as the shell, so the subscriptions do not outlive it.
        viewModel.EmergencyHelp.PropertyChanged += OnEmergencyHelpChanged;
        viewModel.Appearance.PropertyChanged += OnAppearanceChanged;
        viewModel.Header.ModeChanged += OnHeaderModeChanged;
        viewModel.Tamagotchi.PropertyChanged += OnTamagotchiChanged;
        viewModel.Menus.PropertyChanged += OnMenusChanged;
        HeaderPanel.SizeChanged += OnHeaderSizeChanged;
        NoticeStack.ChildAdded += OnNoticeAdded;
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
        Resources[ShowDecorationsKey] = _viewModel.Appearance.ShowDecorations;
        Resources[ShowMoreButtonsKey] = _viewModel.Appearance.ShowMoreButtons;
        Resources[ShowContactNamesKey] = _viewModel.Appearance.ShowContactNames;
    }

    private void OnHeaderSizeChanged(object? sender, EventArgs e)
    {
        // Remembers the natural height of the large header, the target when it expands again.
        if (_viewModel.Header.IsExpanded && HeaderPanel.HeightRequest < 0 && !HeaderPanel.AnimationIsRunning(HeaderAnimationName))
        {
            _expandedHeaderHeight = HeaderPanel.Height;
        }
    }

    private void OnHeaderModeChanged(object? sender, DashboardHeaderMode mode)
    {
        var expand = mode == DashboardHeaderMode.Expanded;
        var targetHeight = expand ? _expandedHeaderHeight : CompactHeader.Height + HeaderPanel.Padding.VerticalThickness;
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

    private async void OnNoticeAdded(object? sender, ElementEventArgs e)
    {
        if (e.Element is not View notice || !_viewModel.Appearance.AnimationsEnabled)
        {
            return;
        }

        notice.Opacity = 0;
        notice.TranslationY = NoticeSlideOffset;
        await Task.WhenAll(
            notice.FadeToAsync(1, NoticeAnimationMilliseconds, Easing.CubicOut),
            notice.TranslateToAsync(0, 0, NoticeAnimationMilliseconds, Easing.CubicOut));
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
