using Android.Content;
using Android.OS;
using Erinnerfant.Services.Power;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Power;

/// <summary>Default <see cref="IBatteryOptimizationService"/> on Android (issue #33).</summary>
public sealed class AndroidBatteryOptimizationService : IBatteryOptimizationService
{
    private readonly ILogger<AndroidBatteryOptimizationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidBatteryOptimizationService"/> class.
    /// </summary>
    public AndroidBatteryOptimizationService(ILogger<AndroidBatteryOptimizationService> logger)
    {
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public bool IsSupported => OperatingSystem.IsAndroidVersionAtLeast(23);

    /// <inheritdoc />
    public bool IsIgnoringBatteryOptimizations()
    {
        if (!IsSupported)
        {
            return true;
        }

        try
        {
            return AppContext.GetSystemService(Context.PowerService) is PowerManager power
                && power.IsIgnoringBatteryOptimizations(AppContext.PackageName);
        }
        catch (Java.Lang.Exception ex)
        {
            _logger.LogWarning(ex, "Reading the battery optimization state failed");
            return false;
        }
    }

    /// <inheritdoc />
    public Task RequestExemptionAsync()
    {
        if (!IsSupported)
        {
            return Task.CompletedTask;
        }

        try
        {
            var intent = new Intent(global::Android.Provider.Settings.ActionRequestIgnoreBatteryOptimizations)
                .SetData(global::Android.Net.Uri.Parse($"package:{AppContext.PackageName}"))!
                .AddFlags(ActivityFlags.NewTask);
            AppContext.StartActivity(intent);
        }
        catch (Exception ex) when (ex is Java.Lang.Exception or InvalidOperationException)
        {
            _logger.LogWarning(ex, "Opening the battery optimization request failed; opening the list instead");
            try
            {
                var list = new Intent(global::Android.Provider.Settings.ActionIgnoreBatteryOptimizationSettings)
                    .AddFlags(ActivityFlags.NewTask);
                AppContext.StartActivity(list);
            }
            catch (Exception fallback) when (fallback is Java.Lang.Exception or InvalidOperationException)
            {
                _logger.LogError(fallback, "Opening the battery optimization settings failed");
            }
        }

        return Task.CompletedTask;
    }
}
