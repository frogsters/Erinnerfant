using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Phone page (issues #97, #119): the dialpad with suggestions from the address book, a short way to the contacts page,
/// dialing requests of other apps and a hint when Erinnerfant is not the default phone app.
/// </summary>
public sealed partial class PhoneViewModel : ViewModelBase
{
    private readonly IDefaultDialerService _defaultDialer;
    private readonly IPendingDialCoordinator _pendingDials;
    private readonly IFeatureFlagService _features;
    private readonly INavigationService _navigation;
    private readonly IUiDispatcher _dispatcher;
    private bool _isActive;

    [ObservableProperty]
    private bool showDefaultDialerBanner;

    [ObservableProperty]
    private bool canOpenContacts;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneViewModel"/> class.
    /// </summary>
    public PhoneViewModel(
        DialpadViewModel dialpad,
        IDefaultDialerService defaultDialer,
        IPendingDialCoordinator pendingDials,
        IFeatureFlagService features,
        INavigationService navigation,
        IUiDispatcher dispatcher,
        ILogger<PhoneViewModel> logger,
        OngoingCallBannerViewModel? ongoingCallBanner = null)
        : base(logger)
    {
        Dialpad = dialpad;
        OngoingCallBanner = ongoingCallBanner;
        _defaultDialer = defaultDialer;
        _pendingDials = pendingDials;
        _features = features;
        _navigation = navigation;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets the dialpad.</summary>
    public DialpadViewModel Dialpad { get; }

    /// <summary>Gets the green status banner shown while a phone call is running (issue #134).</summary>
    public OngoingCallBannerViewModel? OngoingCallBanner { get; }

    /// <summary>Shows a waiting dialing request and follows new ones and the default phone app until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _pendingDials.DialRequested += OnDialRequested;
        TakePendingDial();
        RefreshState();
    }

    /// <summary>Stops following dialing requests.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _pendingDials.DialRequested -= OnDialRequested;
    }

    /// <summary>Reads the address book for the suggestions and the state of the default phone app.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        RefreshState();
        await Dialpad.LoadAsync();
    }

    /// <summary>Opens the contacts page.</summary>
    [RelayCommand]
    private Task OpenContactsAsync() => CanOpenContacts
        ? RunSafeAsync(() => _navigation.GoToAsync(Routes.ContactsTab))
        : Task.CompletedTask;

    /// <summary>Asks the system to make Erinnerfant the default phone app.</summary>
    [RelayCommand]
    private Task RequestDefaultDialerAsync() => RunSafeAsync(async () =>
    {
        await _defaultDialer.RequestDefaultDialerAsync();
        RefreshState();
    });

    private void RefreshState()
    {
        ShowDefaultDialerBanner = _defaultDialer.IsSupported && !_defaultDialer.IsDefaultDialer;
        CanOpenContacts = _features.IsEnabled(FeatureNames.Contacts);
    }

    private void OnDialRequested(object? sender, EventArgs e) =>
        _dispatcher.Post(() =>
        {
            if (_isActive)
            {
                TakePendingDial();
            }
        });

    private void TakePendingDial()
    {
        if (_pendingDials.TryTake(out var number))
        {
            Dialpad.SetNumber(number);
        }
    }
}
