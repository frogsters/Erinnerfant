using System.Collections.ObjectModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models.PermissionOverview;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.PermissionOverview;
using Erinnerfant.Services.Security;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One row of the central permissions overview (issue #124): name, status badge, explanation and the grant action.
/// </summary>
public sealed partial class PermissionRowViewModel : ObservableObject
{
    private readonly AppPermissionStatus _status;

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionRowViewModel"/> class.
    /// </summary>
    public PermissionRowViewModel(AppPermissionStatus status)
    {
        _status = status;
    }

    /// <summary>Gets the identifier of the permission or role.</summary>
    public AppPermissionId Id => _status.Id;

    /// <summary>Gets the German name.</summary>
    public string Title => SettingsTexts.Get(_status.Definition.TitleKey);

    /// <summary>Gets the plain German explanation why Erinnerfant needs it.</summary>
    public string Description => SettingsTexts.Get(_status.Definition.DescriptionKey);

    /// <summary>Gets the status badge text.</summary>
    public string StatusText => _status.State switch
    {
        AppPermissionGrantState.Granted => AppResources.PermissionStatusGranted,
        AppPermissionGrantState.NotRequiredOnThisVersion => AppResources.PermissionStatusNotRequired,
        AppPermissionGrantState.Unsupported => AppResources.PermissionStatusUnsupported,
        AppPermissionGrantState.PartiallyGranted => AppResources.PermissionStatusPartial,
        _ when _status.IsOptional => AppResources.PermissionStatusOptional,
        _ => AppResources.PermissionStatusDenied,
    };

    /// <summary>Gets a value indicating whether the badge shows the calm "granted" style.</summary>
    public bool IsGranted => _status.IsGranted;

    /// <summary>Gets a value indicating whether the badge shows the warning "missing" style.</summary>
    public bool IsMissing => !_status.IsGranted && _status.IsApplicable && !_status.IsOptional;

    /// <summary>Gets a value indicating whether the badge shows the neutral style (partly, optional, unavailable).</summary>
    public bool IsNeutral => !IsGranted && !IsMissing;

    /// <summary>
    /// Gets the note shown when the related function is switched off, the entry is an optional role, or the call log may not
    /// be requested before Erinnerfant is the default phone app (issue #148).
    /// </summary>
    public string? FeatureHint => NeedsDefaultDialerFirst
        ? AppResources.PermissionCallLogNeedsDialerHint
        : !_status.IsFeatureActive
        ? AppResources.PermissionFeatureInactiveHint
        : _status.Definition.IsOptional && !_status.IsGranted ? AppResources.PermissionOptionalRoleHint : null;

    /// <summary>Gets a value indicating whether <see cref="FeatureHint"/> is shown.</summary>
    public bool HasFeatureHint => FeatureHint is not null;

    /// <summary>
    /// Gets a value indicating whether the call log row first needs Erinnerfant as the default phone app (issue #148).
    /// </summary>
    public bool NeedsDefaultDialerFirst => _status.NeedsDefaultDialerFirst;

    /// <summary>Gets a value indicating whether the action button is shown.</summary>
    public bool ShowsAction => (!_status.IsGranted || NeedsDefaultDialerFirst) && _status.IsApplicable;

    /// <summary>Gets the action button text.</summary>
    public string ActionText => NeedsDefaultDialerFirst
        ? AppResources.PhoneDefaultBannerButton
        : _status.CanRequestDirectly
        ? AppResources.PermissionGrantButton
        : AppResources.PermissionOpenSettingsButton;

    /// <summary>Gets the name read by screen readers.</summary>
    public string AccessibleName => string.Join(", ", new[] { Title, StatusText, Description, FeatureHint }.Where(t => !string.IsNullOrEmpty(t)));
}

/// <summary>One group of rows of the central permissions overview (issue #124).</summary>
public sealed class PermissionGroupViewModel
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionGroupViewModel"/> class.
    /// </summary>
    public PermissionGroupViewModel(string title, IEnumerable<PermissionRowViewModel> rows)
    {
        Title = title;
        Rows = new ObservableCollection<PermissionRowViewModel>(rows);
    }

    /// <summary>Gets the group heading.</summary>
    public string Title { get; }

    /// <summary>Gets the rows of the group.</summary>
    public ObservableCollection<PermissionRowViewModel> Rows { get; }
}

/// <summary>
/// Admin view model of the central permissions overview (issue #124): all Android permissions and system roles with their
/// live status, grouped into runtime permissions and special access and roles.
/// </summary>
public partial class PermissionsSettingsViewModel : AdminViewModelBase
{
    private readonly IPermissionsOverviewService _overview;

    [ObservableProperty]
    private string summaryText = string.Empty;

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionsSettingsViewModel"/> class.
    /// </summary>
    public PermissionsSettingsViewModel(
        IAdminSessionService adminSession,
        IPermissionsOverviewService overview,
        ILogger<PermissionsSettingsViewModel> logger,
        DefaultDialerHintViewModel dialerHint)
        : base(adminSession, logger)
    {
        _overview = overview;
        DialerHint = dialerHint;
    }

    /// <summary>Gets the recommendation to make Erinnerfant the default phone app (issue #155).</summary>
    public DefaultDialerHintViewModel DialerHint { get; }

    /// <summary>Gets the groups of permissions in display order.</summary>
    public ObservableCollection<PermissionGroupViewModel> Groups { get; } = new();

    /// <summary>Gets a value indicating whether the platform has Android permissions.</summary>
    public bool IsSupported => _overview.IsSupported;

    /// <summary>Gets a value indicating whether the hint for unsupported platforms is shown.</summary>
    public bool IsUnsupported => !IsSupported;

    /// <summary>Reads the live status of all entries; called whenever the page appears or the app resumes.</summary>
    [RelayCommand]
    private Task RefreshAsync() => RunSafeAsync(async () =>
    {
        DialerHint.Refresh();
        var statuses = await _overview.GetStatusesAsync();
        Groups.Clear();
        AddGroup(AppResources.PermissionsRuntimeGroup, statuses, AppPermissionCategory.Runtime);
        AddGroup(AppResources.PermissionsSpecialGroup, statuses, AppPermissionCategory.SpecialAccess);
        SummaryText = FormatSummary(statuses);
    });

    /// <summary>Requests the permission of <paramref name="row"/> or opens its system settings, then refreshes.</summary>
    [RelayCommand]
    private Task RunActionAsync(PermissionRowViewModel? row) => RunAdminAsync(async () =>
    {
        if (row is null)
        {
            return;
        }

        await _overview.RequestAsync(row.Id);
        await RefreshAsync();
    });

    /// <summary>Opens the Android app info page.</summary>
    [RelayCommand]
    private Task OpenAppSettingsAsync() => RunAdminAsync(async () =>
    {
        if (!await _overview.OpenAppSettingsAsync())
        {
            ErrorMessage = AppResources.ErrorGeneric;
        }
    });

    /// <summary>Formats the summary "X von Y erteilt" of <paramref name="statuses"/>.</summary>
    public static string FormatSummary(IReadOnlyList<AppPermissionStatus> statuses)
    {
        if (statuses.Count == 0 || statuses.All(s => !s.IsApplicable))
        {
            return AppResources.PermissionsUnsupported;
        }

        var (granted, total) = IPermissionsOverviewService.CountGranted(statuses);
        if (granted == total)
        {
            return string.Format(CultureInfo.CurrentCulture, AppResources.PermissionsSummaryAllGranted, total);
        }

        var missing = statuses.Count(s => s.IsApplicable && !s.IsGranted && !s.IsOptional);
        return missing > 0
            ? string.Format(CultureInfo.CurrentCulture, AppResources.PermissionsSummaryMissingFormat, granted, total, missing)
            : string.Format(CultureInfo.CurrentCulture, AppResources.PermissionsSummaryFormat, granted, total);
    }

    private void AddGroup(string title, IReadOnlyList<AppPermissionStatus> statuses, AppPermissionCategory category)
    {
        var rows = statuses.Where(s => s.Definition.Category == category && s.IsApplicable)
            .Select(s => new PermissionRowViewModel(s))
            .ToList();
        if (rows.Count > 0)
        {
            Groups.Add(new PermissionGroupViewModel(title, rows));
        }
    }
}
