using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Services.Phone;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Phone page of the bottom navigation (issue #97): switches between the dialpad and the phonebook, takes dialing requests of
/// other apps and points out when Erinnerfant is not the default phone app.
/// </summary>
public sealed partial class PhoneViewModel : ViewModelBase
{
    private readonly IDefaultDialerService _defaultDialer;
    private readonly IPendingDialCoordinator _pendingDials;
    private readonly IUiDispatcher _dispatcher;
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPhonebookMode))]
    private bool isDialpadMode = true;

    [ObservableProperty]
    private bool showDefaultDialerBanner;

    /// <summary>
    /// Initializes a new instance of the <see cref="PhoneViewModel"/> class.
    /// </summary>
    public PhoneViewModel(
        DialpadViewModel dialpad,
        PhonebookViewModel phonebook,
        IDefaultDialerService defaultDialer,
        IPendingDialCoordinator pendingDials,
        IUiDispatcher dispatcher,
        ILogger<PhoneViewModel> logger)
        : base(logger)
    {
        Dialpad = dialpad;
        Phonebook = phonebook;
        _defaultDialer = defaultDialer;
        _pendingDials = pendingDials;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets the dialpad.</summary>
    public DialpadViewModel Dialpad { get; }

    /// <summary>Gets the phonebook.</summary>
    public PhonebookViewModel Phonebook { get; }

    /// <summary>Gets a value indicating whether the phonebook is shown.</summary>
    public bool IsPhonebookMode => !IsDialpadMode;

    /// <summary>Shows a waiting dialing request and follows new ones, the phonebook and the default phone app until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _pendingDials.DialRequested += OnDialRequested;
        Phonebook.Activate();
        TakePendingDial();
        RefreshDefaultDialer();
    }

    /// <summary>Stops following changes.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _pendingDials.DialRequested -= OnDialRequested;
        Phonebook.Deactivate();
    }

    /// <summary>Reads the phonebook for both views and the state of the default phone app.</summary>
    [RelayCommand]
    private async Task LoadAsync()
    {
        RefreshDefaultDialer();
        await Phonebook.LoadCommand.ExecuteAsync(null);
        await Dialpad.LoadAsync();
    }

    [RelayCommand]
    private void ShowDialpad() => IsDialpadMode = true;

    [RelayCommand]
    private void ShowPhonebook() => IsDialpadMode = false;

    /// <summary>Asks the system to make Erinnerfant the default phone app.</summary>
    [RelayCommand]
    private Task RequestDefaultDialerAsync() => RunSafeAsync(async () =>
    {
        await _defaultDialer.RequestDefaultDialerAsync();
        RefreshDefaultDialer();
    });

    private void RefreshDefaultDialer() =>
        ShowDefaultDialerBanner = _defaultDialer.IsSupported && !_defaultDialer.IsDefaultDialer;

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
            IsDialpadMode = true;
            Dialpad.SetNumber(number);
        }
    }
}
