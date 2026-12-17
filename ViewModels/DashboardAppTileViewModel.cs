using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Apps;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One quick-launch app tile on the start page and in the app drawer (issue #38): icon and name; a tap starts the app. A small
/// badge at the icon shows the number of new notifications of the app (issue #65).
/// </summary>
public sealed partial class DashboardAppTileViewModel : ObservableObject
{
    private readonly Func<DashboardAppTileViewModel, Task> _open;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasBadge), nameof(BadgeText), nameof(AccessibleName))]
    private int badgeCount;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardAppTileViewModel"/> class.
    /// </summary>
    /// <param name="app">The installed app.</param>
    /// <param name="open">Starts the app.</param>
    public DashboardAppTileViewModel(InstalledAppInfo app, Func<DashboardAppTileViewModel, Task> open)
    {
        ArgumentNullException.ThrowIfNull(app);
        PackageName = app.PackageName;
        Name = app.DisplayName;
        IconPath = app.IconPath;
        _open = open;
    }

    /// <summary>Gets the Android package name.</summary>
    public string PackageName { get; }

    /// <summary>Gets the app name.</summary>
    public string Name { get; }

    /// <summary>Gets the path of the cached app icon, if any.</summary>
    public string? IconPath { get; }

    /// <summary>Gets a value indicating whether the app icon is shown.</summary>
    public bool HasIcon => !string.IsNullOrEmpty(IconPath);

    /// <summary>Gets a value indicating whether the first letter is shown instead of an icon.</summary>
    public bool ShowsInitial => !HasIcon;

    /// <summary>Gets the first letter of the name.</summary>
    public string Initial => QuickLaunchPresentation.GetInitial(Name);

    /// <summary>Gets a value indicating whether the badge with the number of new notifications is shown.</summary>
    public bool HasBadge => BadgeCount > 0;

    /// <summary>Gets the text of the badge, e.g. "3" or "9+".</summary>
    public string BadgeText => AppNotificationBadges.Format(BadgeCount);

    /// <summary>Gets the name read by the screen reader, e.g. "WhatsApp öffnen" or "WhatsApp öffnen, neue Benachrichtigungen: 3".</summary>
    public string AccessibleName
    {
        get
        {
            var open = string.Format(CultureInfo.CurrentCulture, AppResources.DashboardAppOpenFormat, Name);
            return HasBadge
                ? string.Format(CultureInfo.CurrentCulture, AppResources.DashboardAppBadgeAccessibleFormat, open, BadgeText)
                : open;
        }
    }

    /// <summary>
    /// Gets a value indicating whether <paramref name="other"/> shows the same tile: the same app, name and icon (issue #54),
    /// so a reload can keep this instance.
    /// </summary>
    public bool ShowsSameAs(DashboardAppTileViewModel other)
    {
        ArgumentNullException.ThrowIfNull(other);
        return PackageName == other.PackageName && Name == other.Name && IconPath == other.IconPath;
    }

    [RelayCommand]
    private Task OpenAsync() => _open(this);
}
