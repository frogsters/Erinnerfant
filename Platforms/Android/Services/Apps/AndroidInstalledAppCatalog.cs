using System.Collections.Concurrent;
using Android.Content;
using Android.Content.PM;
using Android.Graphics;
using Erinnerfant.Models;
using Erinnerfant.Services.Apps;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;
using Path = System.IO.Path;

namespace Erinnerfant.Platforms.Android.Services.Apps;

/// <summary>
/// <see cref="IInstalledAppCatalog"/> on the launcher activities of the device (<c>ACTION_MAIN</c> with
/// <c>CATEGORY_LAUNCHER</c>). Android 11+ shows them thanks to the matching <c>&lt;queries&gt;</c> entry of the
/// manifest, so no <c>QUERY_ALL_PACKAGES</c> permission is needed. Icons are drawn into PNG files in the cache folder
/// once per process, so updated apps get their new icon after a restart.
/// </summary>
public sealed class AndroidInstalledAppCatalog : IInstalledAppCatalog
{
    private const int IconSizePixels = 144;
    private const string IconFolderName = "app-icons";

    private static readonly ConcurrentDictionary<string, bool> RefreshedIcons = new(StringComparer.Ordinal);

    private readonly ILogger<AndroidInstalledAppCatalog> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidInstalledAppCatalog"/> class.
    /// </summary>
    public AndroidInstalledAppCatalog(ILogger<AndroidInstalledAppCatalog> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public Task<IReadOnlyList<InstalledAppInfo>> GetLaunchableAppsAsync(
        IReadOnlyCollection<string>? packageNames = null,
        CancellationToken cancellationToken = default) =>
        Task.Run(() => Query(packageNames, cancellationToken), cancellationToken);

    private IReadOnlyList<InstalledAppInfo> Query(IReadOnlyCollection<string>? packageNames, CancellationToken cancellationToken)
    {
        var context = AndroidApplication.Context;
        var packageManager = context.PackageManager ?? throw new InvalidOperationException("The package manager is not available.");
        var wanted = packageNames is null ? null : new HashSet<string>(packageNames, StringComparer.Ordinal);
        var launcher = new Intent(Intent.ActionMain).AddCategory(Intent.CategoryLauncher);
        var activities = OperatingSystem.IsAndroidVersionAtLeast(33)
            ? packageManager.QueryIntentActivities(launcher, PackageManager.ResolveInfoFlags.Of(0))
            : packageManager.QueryIntentActivities(launcher, (PackageInfoFlags)0);

        var folder = Path.Combine(FileSystem.CacheDirectory, IconFolderName);
        Directory.CreateDirectory(folder);
        var apps = new List<InstalledAppInfo>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var info in activities)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var package = info.ActivityInfo?.PackageName;
            if (package is null || package == context.PackageName || !seen.Add(package) || (wanted is not null && !wanted.Contains(package)))
            {
                continue;
            }

            var label = info.LoadLabel(packageManager)?.Trim();
            apps.Add(new InstalledAppInfo(package, string.IsNullOrEmpty(label) ? package : label, CacheIcon(info, packageManager, folder, package)));
        }

        return apps
            .OrderBy(a => a.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(a => a.PackageName, StringComparer.Ordinal)
            .ToList();
    }

    private string? CacheIcon(ResolveInfo info, PackageManager packageManager, string folder, string package)
    {
        var path = Path.Combine(folder, package + ".png");
        if (RefreshedIcons.ContainsKey(package) && File.Exists(path))
        {
            return path;
        }

        try
        {
            using var drawable = info.LoadIcon(packageManager);
            if (drawable is null)
            {
                return File.Exists(path) ? path : null;
            }

            using var bitmap = Bitmap.CreateBitmap(IconSizePixels, IconSizePixels, Bitmap.Config.Argb8888!);
            using var canvas = new Canvas(bitmap);
            drawable.SetBounds(0, 0, IconSizePixels, IconSizePixels);
            drawable.Draw(canvas);

            // Written to a temporary file first, so the start page never reads a half-written icon.
            var temporary = path + ".tmp";
            using (var stream = File.Create(temporary))
            {
                bitmap.Compress(Bitmap.CompressFormat.Png!, 100, stream);
            }

            File.Move(temporary, path, overwrite: true);
            RefreshedIcons[package] = true;
            return path;
        }
        catch (Exception ex)
        {
            // A missing icon only means the first letter of the name is shown instead.
            _logger.LogWarning(ex, "Caching the icon of {Package} failed", package);
            return File.Exists(path) ? path : null;
        }
    }
}
