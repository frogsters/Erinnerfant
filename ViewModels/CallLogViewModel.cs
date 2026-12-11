using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// View model of the calls page: call log access on Android, the recent calls with their
/// "Worum ging es?" button and the manual entry that is the only way on iOS.
/// </summary>
public partial class CallLogViewModel : ViewModelBase
{
    private readonly ICallLogService _callLog;
    private readonly ICallPermissionService _permissions;
    private readonly ICallNotificationService _notifications;
    private readonly INavigationService _navigation;
    private readonly TimeProvider _timeProvider;

    [ObservableProperty]
    private bool isCallLogSupported;

    [ObservableProperty]
    private bool needsPermission;

    [ObservableProperty]
    private bool needsNotificationPermission;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPermissionMessage))]
    private string? permissionMessage;

    [ObservableProperty]
    private bool showRecentCalls;

    [ObservableProperty]
    private bool hasNoCalls;

    [ObservableProperty]
    private IReadOnlyList<CallCardViewModel> calls = Array.Empty<CallCardViewModel>();

    /// <summary>
    /// Initializes a new instance of the <see cref="CallLogViewModel"/> class.
    /// </summary>
    public CallLogViewModel(
        ICallLogService callLog,
        ICallPermissionService permissions,
        ICallNotificationService notifications,
        INavigationService navigation,
        TimeProvider timeProvider,
        ILogger<CallLogViewModel> logger)
        : base(logger)
    {
        _callLog = callLog;
        _permissions = permissions;
        _notifications = notifications;
        _navigation = navigation;
        _timeProvider = timeProvider;
        IsCallLogSupported = callLog.IsCallLogSupported;
    }

    /// <summary>Gets a value indicating whether only manual entry is possible because the platform locks the call log.</summary>
    public bool IsManualOnly => !IsCallLogSupported;

    /// <summary>Gets a value indicating whether <see cref="PermissionMessage"/> is shown.</summary>
    public bool HasPermissionMessage => !string.IsNullOrEmpty(PermissionMessage);

    /// <summary>Loads the access state and the recent calls.</summary>
    [RelayCommand]
    private Task LoadAsync() => RunSafeAsync(async () =>
    {
        var hasAccess = _callLog.HasCallLogAccess;
        NeedsPermission = IsCallLogSupported && !hasAccess;
        NeedsNotificationPermission = hasAccess && !_notifications.CanNotify;
        ShowRecentCalls = hasAccess;
        if (!hasAccess)
        {
            Calls = Array.Empty<CallCardViewModel>();
            HasNoCalls = false;
            return;
        }

        var recent = await _callLog.GetRecentCallsAsync();
        Calls = recent.Select(c => new CallCardViewModel(c, _timeProvider, OpenCallAsync)).ToArray();
        HasNoCalls = Calls.Count == 0;
    });

    /// <summary>Asks for call log and notification access, then starts the background check.</summary>
    [RelayCommand]
    private async Task RequestAccessAsync()
    {
        var granted = await _permissions.RequestAccessAsync();
        PermissionMessage = granted ? null : AppResources.CallLogPermissionDenied;
        await _callLog.SyncMonitoringAsync();
        await LoadAsync();
    }

    [RelayCommand]
    private Task AddManualCallAsync() =>
        RunSafeAsync(() => _navigation.PushAsync(Routes.CallNote, CallNoteViewModel.CreateManualParameters()));

    private Task OpenCallAsync(CallLogEntry entry) => RunSafeAsync(async () =>
    {
        var call = await _callLog.TrackCallAsync(entry);
        await _navigation.PushAsync(Routes.CallNote, CallNoteViewModel.CreateParameters(call.Id, startVoiceInput: false));
    });
}
