using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The call section of the diary filter "Telefonate" (issue #55), which replaced the separate calls page: access to
/// the Android call log and its notifications, and the manual entry that is the only way on iOS.
/// </summary>
public partial class DiaryCallAccessViewModel : ViewModelBase
{
    private readonly ICallLogService _callLog;
    private readonly ICallPermissionService _permissions;
    private readonly ICallNotificationService _notifications;
    private readonly INavigationService _navigation;

    [ObservableProperty]
    private bool needsPermission;

    [ObservableProperty]
    private bool needsNotificationPermission;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPermissionMessage))]
    private string? permissionMessage;

    /// <summary>
    /// Initializes a new instance of the <see cref="DiaryCallAccessViewModel"/> class.
    /// </summary>
    public DiaryCallAccessViewModel(
        ICallLogService callLog,
        ICallPermissionService permissions,
        ICallNotificationService notifications,
        INavigationService navigation,
        ILogger<DiaryCallAccessViewModel> logger)
        : base(logger)
    {
        _callLog = callLog;
        _permissions = permissions;
        _notifications = notifications;
        _navigation = navigation;
    }

    /// <summary>Gets a value indicating whether only manual entry is possible because the platform locks the call log.</summary>
    public bool IsManualOnly => !_callLog.IsCallLogSupported;

    /// <summary>Gets a value indicating whether <see cref="PermissionMessage"/> is shown.</summary>
    public bool HasPermissionMessage => !string.IsNullOrEmpty(PermissionMessage);

    /// <summary>Reads the access state.</summary>
    public void Refresh()
    {
        var hasAccess = _callLog.HasCallLogAccess;
        NeedsPermission = _callLog.IsCallLogSupported && !hasAccess;
        NeedsNotificationPermission = hasAccess && !_notifications.CanNotify;
    }

    /// <summary>Asks for call log and notification access, then starts the background check.</summary>
    [RelayCommand]
    private Task RequestAccessAsync() => RunSafeAsync(async () =>
    {
        var granted = await _permissions.RequestAccessAsync();
        PermissionMessage = granted ? null : AppResources.CallLogPermissionDenied;
        await _callLog.SyncMonitoringAsync();
        Refresh();
    });

    /// <summary>Opens the note of a call entered by hand.</summary>
    [RelayCommand]
    private Task AddManualCallAsync() => RunSafeAsync(() => _navigation.PushAsync(Routes.CallNote));
}
