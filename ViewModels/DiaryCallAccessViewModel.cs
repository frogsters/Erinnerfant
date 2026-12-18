using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The call section of the diary filter "Telefonate" (issue #55), which replaced the separate calls page: the call detection
/// setup (phone state and notifications, then the call screening role, issue #69) and the manual entry that is the only way on iOS.
/// </summary>
public partial class DiaryCallAccessViewModel : ViewModelBase
{
    private readonly ICallLogService _callLog;
    private readonly ICallDetectionAccess _access;
    private readonly ICallNotificationService _notifications;
    private readonly INavigationService _navigation;

    /// <summary>Gets the recommendation to make Erinnerfant the default phone app (issue #155).</summary>
    public DefaultDialerHintViewModel DialerHint { get; }

    [ObservableProperty]
    private bool needsPermission;

    [ObservableProperty]
    private bool needsNotificationPermission;

    [ObservableProperty]
    private bool needsCallScreening;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPermissionMessage))]
    private string? permissionMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryCallAccessViewModel"/> class.
    /// </summary>
    public DiaryCallAccessViewModel(
        ICallLogService callLog,
        ICallDetectionAccess access,
        ICallNotificationService notifications,
        INavigationService navigation,
        ILogger<DiaryCallAccessViewModel> logger,
        DefaultDialerHintViewModel dialerHint)
        : base(logger)
    {
        DialerHint = dialerHint;
        _callLog = callLog;
        _access = access;
        _notifications = notifications;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether only manual entry is possible because the platform reports no calls.</summary>
    public bool IsManualOnly => !_callLog.IsCallLogSupported;

    /// <summary>Gets a value indicating whether <see cref="PermissionMessage"/> is shown.</summary>
    public bool HasPermissionMessage => !string.IsNullOrEmpty(PermissionMessage);

    /// <summary>Reads the access state.</summary>
    public void Refresh()
    {
        var hasAccess = _callLog.HasCallLogAccess;
        NeedsPermission = _callLog.IsCallLogSupported && !hasAccess;
        NeedsNotificationPermission = hasAccess && !_notifications.CanNotify;
        NeedsCallScreening = hasAccess && !_access.IsCallScreeningRoleHeld;
        DialerHint.Refresh();
    }

    /// <summary>
    /// Sets up call detection with one tap: the phone state and notifications first, then the call screening role so calls
    /// outside Erinnerfant are noted too. Calls from the contact tiles are noted with the phone state alone.
    /// </summary>
    [RelayCommand]
    private Task RequestAccessAsync() => RunSafeAsync(async () =>
    {
        var granted = await _access.RequestCallStateAccessAsync();
        PermissionMessage = granted ? null : AppResources.CallLogPermissionDenied;
        if (granted && !_access.IsCallScreeningRoleHeld)
        {
            await _access.RequestCallScreeningRoleAsync();
        }

        Refresh();
    });

    /// <summary>Asks for the call screening role, so calls made or received outside Erinnerfant are noted too.</summary>
    [RelayCommand]
    private Task RequestCallScreeningAsync() => RunSafeAsync(async () =>
    {
        await _access.RequestCallScreeningRoleAsync();
        Refresh();
    });

    /// <summary>Opens the note of a call entered by hand.</summary>
    [RelayCommand]
    private Task AddManualCallAsync() => RunSafeAsync(() => _navigation.PushAsync(Routes.CallNote));
}
