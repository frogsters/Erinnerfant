using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Threading;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The missed-call hint at the top of the start page (issue #116): "Sie haben einen verpassten Anruf" or "Sie haben 3 verpasste
/// Anrufe", never with a name or a number, because many seniors do not open the notification shade. A tap opens the call list
/// of the phone app and clears the hint; when else it disappears is decided by <see cref="IMissedCallNoticeService"/>.
/// </summary>
/// <remarks>Follows <see cref="IMissedCallNoticeService"/> only between <see cref="Activate"/> and <see cref="Deactivate"/>.</remarks>
public sealed partial class DashboardMissedCallsViewModel : ViewModelBase
{
    private readonly IMissedCallNoticeService _notice;
    private readonly IDeviceDialerLauncher _dialer;
    private readonly IUiDispatcher _dispatcher;
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsVisible), nameof(Text))]
    private int count;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardMissedCallsViewModel"/> class.
    /// </summary>
    public DashboardMissedCallsViewModel(
        IMissedCallNoticeService notice,
        IDeviceDialerLauncher dialer,
        IUiDispatcher dispatcher,
        ILogger<DashboardMissedCallsViewModel> logger)
        : base(logger)
    {
        _notice = notice;
        _dialer = dialer;
        _dispatcher = dispatcher;
    }

    /// <summary>Gets a value indicating whether the hint is shown, i.e. at least one missed call is open.</summary>
    public bool IsVisible => Count > 0;

    /// <summary>Gets the text of the hint, in the singular for exactly one call.</summary>
    public string Text => Count == 1
        ? AppResources.DashboardMissedCallsOne
        : string.Format(CultureInfo.CurrentCulture, AppResources.DashboardMissedCallsFormat, Count);

    /// <summary>Reads the open missed calls and follows their changes until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        if (!_isActive)
        {
            _isActive = true;
            _notice.Changed += OnNoticeChanged;
        }

        Refresh();
    }

    /// <summary>Stops following the missed calls.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _notice.Changed -= OnNoticeChanged;
    }

    /// <summary>Opens the call list of the phone app and clears the hint, also if no phone app could be opened.</summary>
    [RelayCommand]
    private Task OpenAsync() => RunSafeAsync(async () =>
    {
        try
        {
            if (!await _dialer.OpenCallHistoryAsync())
            {
                Logger.LogWarning("The call list could not be opened from the missed-call hint");
            }
        }
        finally
        {
            _notice.Acknowledge();
            Refresh();
        }
    });

    private void OnNoticeChanged(object? sender, EventArgs e) => _dispatcher.Post(Refresh);

    private void Refresh() => Count = _notice.Count;
}
