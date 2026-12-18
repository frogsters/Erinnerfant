using Erinnerfant.Models.PermissionOverview;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.PermissionOverview;

/// <summary>
/// Default <see cref="IPermissionsOverviewService"/> (issue #124): combines the platform grant states with the switches of
/// the related functions, so permissions of switched-off functions stay visible and are marked as optional.
/// </summary>
public sealed class PermissionsOverviewService : IPermissionsOverviewService
{
    private readonly IPermissionPlatform _platform;
    private readonly IFeatureFlagService _features;
    private readonly ISettingsService _settings;
    private readonly IPlaceTrackingService _tracking;
    private readonly IAppSettingsLauncher _appSettings;
    private readonly ILogger<PermissionsOverviewService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionsOverviewService"/> class.
    /// </summary>
    public PermissionsOverviewService(
        IPermissionPlatform platform,
        IFeatureFlagService features,
        ISettingsService settings,
        IPlaceTrackingService tracking,
        IAppSettingsLauncher appSettings,
        ILogger<PermissionsOverviewService> logger)
    {
        _platform = platform;
        _features = features;
        _settings = settings;
        _tracking = tracking;
        _appSettings = appSettings;
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => _platform.IsSupported;

    /// <inheritdoc />
    public async Task<IReadOnlyList<AppPermissionStatus>> GetStatusesAsync()
    {
        var trackingEnabled = await IsTrackingEnabledAsync().ConfigureAwait(false);
        var result = new List<AppPermissionStatus>(PermissionCatalog.Entries.Count);
        foreach (var definition in PermissionCatalog.Entries)
        {
            AppPermissionGrantState state;
            var canRequest = false;
            try
            {
                state = _platform.GetState(definition.Id);
                canRequest = _platform.CanRequestDirectly(definition.Id);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Reading the state of {Permission} failed", definition.Id);
                state = AppPermissionGrantState.Denied;
            }

            result.Add(new AppPermissionStatus(definition, state, IsFeatureActive(definition.Id, trackingEnabled), canRequest));
        }

        return result;
    }

    /// <inheritdoc />
    public async Task RequestAsync(AppPermissionId id)
    {
        try
        {
            await _platform.RequestAsync(id).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting {Permission} failed", id);
        }
    }

    /// <inheritdoc />
    public Task<bool> OpenAppSettingsAsync() => _appSettings.OpenAsync();

    private bool IsFeatureActive(AppPermissionId id, bool trackingEnabled)
    {
        try
        {
            var places = _features.IsEnabled(FeatureNames.Places);
            var calls = _features.IsEnabled(FeatureNames.CallLog) || _features.IsEnabled(FeatureNames.Diary);
            return id switch
            {
                AppPermissionId.PhoneState or AppPermissionId.CallLog or AppPermissionId.CallScreening => calls,
                AppPermissionId.SendSms => _features.IsEnabled(FeatureNames.EmergencyHelp),
                AppPermissionId.Calendar => _features.IsEnabled(FeatureNames.DeviceCalendar),
                AppPermissionId.LocationForeground => places || _features.IsEnabled(FeatureNames.EmergencyHelp),
                AppPermissionId.LocationBackground or AppPermissionId.Bluetooth => places && trackingEnabled,
                AppPermissionId.Microphone => _features.IsEnabled(FeatureNames.VoiceInput),
                AppPermissionId.HomeLauncher => _settings.Current.EnableHomeLauncher,
                _ => true,
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the feature switches for {Permission} failed", id);
            return true;
        }
    }

    private async Task<bool> IsTrackingEnabledAsync()
    {
        try
        {
            return (await _tracking.GetSettingsAsync().ConfigureAwait(false)).IsTrackingEnabled;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Reading the tracking settings failed");
            return false;
        }
    }
}
