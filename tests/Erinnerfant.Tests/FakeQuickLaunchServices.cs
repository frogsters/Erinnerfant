using Erinnerfant.Models;
using Erinnerfant.Services.Apps;
using Erinnerfant.Services.Kiosk;
using Erinnerfant.Services.Settings;

namespace Erinnerfant.Tests;

internal sealed class FakeQuickLaunchAppSettingsService : IQuickLaunchAppSettingsService
{
    public event EventHandler<IReadOnlyList<string>>? Changed;

    public IReadOnlyList<string> PackageNames { get; private set; } = [];

    public IReadOnlyList<string> FavoritePackageNames { get; private set; } = [];

    public int SaveCount { get; private set; }

    public bool ShowBadges { get; private set; } = true;

    public void SetShowBadges(bool showBadges) => ShowBadges = showBadges;

    /// <summary>Approves <paramref name="packageNames"/> with every one as a favorite, like a choice from before issue #65.</summary>
    public void Save(IReadOnlyList<string> packageNames) => Save(packageNames, packageNames.ToList());

    public void Save(IReadOnlyList<string> packageNames, IReadOnlyCollection<string> favoritePackageNames)
    {
        PackageNames = QuickLaunchAppSettingsStorage.Normalize(packageNames);
        FavoritePackageNames = QuickLaunchAppSettingsStorage.RestrictToApproved(PackageNames, favoritePackageNames);
        SaveCount++;
        Changed?.Invoke(this, PackageNames);
    }
}

internal sealed class FakeAppUsageHistoryService : IAppUsageHistoryService
{
    public IReadOnlyList<string> RecentPackageNames { get; private set; } = [];

    public void RecordLaunch(string packageName) => RecentPackageNames = AppUsageHistory.Record(RecentPackageNames, packageName);
}

internal sealed class FakeInstalledAppCatalog(params InstalledAppInfo[] apps) : IInstalledAppCatalog
{
    private readonly List<InstalledAppInfo> _apps = [.. apps];

    public bool IsSupported => true;

    public Exception? Failure { get; set; }

    /// <summary>When set, reading the apps waits until this task completes, so a test can look at the loading state.</summary>
    public Task? Gate { get; set; }

    public void Remove(string packageName) => _apps.RemoveAll(a => a.PackageName == packageName);

    public async Task<IReadOnlyList<InstalledAppInfo>> GetLaunchableAppsAsync(
        IReadOnlyCollection<string>? packageNames = null,
        CancellationToken cancellationToken = default)
    {
        if (Gate is not null)
        {
            await Gate;
        }

        if (Failure is not null)
        {
            throw Failure;
        }

        IReadOnlyList<InstalledAppInfo> result = _apps
            .Where(a => packageNames is null || packageNames.Contains(a.PackageName))
            .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        return result;
    }
}

internal sealed class FakeExternalAppLauncher : IExternalAppLauncher
{
    public ExternalAppLaunchResult Result { get; set; } = ExternalAppLaunchResult.Launched;

    public List<string> Launched { get; } = new();

    public ExternalAppLaunchResult Launch(string packageName)
    {
        if (Result == ExternalAppLaunchResult.Launched)
        {
            Launched.Add(packageName);
        }

        return Result;
    }
}

/// <summary>Allows other apps while the fake kiosk is inactive; <see cref="Raise"/> stands for the status poll noticing a change.</summary>
internal sealed class FakeExternalAppPolicy(IKioskService kiosk) : IExternalAppPolicy
{
    public event EventHandler? Changed;

    public bool AreExternalAppsAllowed => !kiosk.IsActive;

    public int Subscribers => Changed?.GetInvocationList().Length ?? 0;

    public void Raise() => Changed?.Invoke(this, EventArgs.Empty);
}

internal sealed class FakeExternalAppPlatform(params string[] installed) : IExternalAppPlatform
{
    private readonly HashSet<string> _installed = new(installed, StringComparer.Ordinal);

    public HashSet<string> PermittedInLockTask { get; } = new(StringComparer.Ordinal);

    public Exception? Failure { get; set; }

    public List<string> Launched { get; } = new();

    public bool IsInstalled(string packageName) => _installed.Contains(packageName);

    public bool IsPermittedInLockTask(string packageName) => PermittedInLockTask.Contains(packageName);

    public bool TryLaunch(string packageName)
    {
        if (Failure is not null)
        {
            throw Failure;
        }

        if (!_installed.Contains(packageName))
        {
            return false;
        }

        Launched.Add(packageName);
        return true;
    }
}

internal sealed class FakeAppNotificationBadgeService : IAppNotificationBadgeService
{
    private IReadOnlyDictionary<string, int> _counts = new Dictionary<string, int>(StringComparer.Ordinal);

    public event EventHandler? BadgesChanged;

    public bool IsSupported { get; set; } = true;

    public bool HasAccess { get; set; }

    public int OpenAccessSettingsCount { get; private set; }

    public IReadOnlyDictionary<string, int> Counts => _counts;

    public void SetCounts(IReadOnlyDictionary<string, int> counts)
    {
        _counts = counts;
        BadgesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void OpenAccessSettings() => OpenAccessSettingsCount++;
}
