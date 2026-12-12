using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Apps;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One chosen quick-launch app in the order of the start page (issue #38), moved up and down by the admin. An app
/// uninstalled meanwhile stays listed and marked, so the admin can remove it.
/// </summary>
public sealed partial class QuickLaunchSelectedAppViewModel : ObservableObject
{
    private readonly Action<QuickLaunchSelectedAppViewModel, int> _move;
    private readonly Action<QuickLaunchSelectedAppViewModel> _remove;

    [ObservableProperty]
    private bool canMoveUp;

    [ObservableProperty]
    private bool canMoveDown;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuickLaunchSelectedAppViewModel"/> class.
    /// </summary>
    /// <param name="entry">The chosen app matched against the installed apps.</param>
    /// <param name="move">Moves the app by the given offset.</param>
    /// <param name="remove">Removes the app from the choice.</param>
    public QuickLaunchSelectedAppViewModel(
        QuickLaunchEntry entry,
        Action<QuickLaunchSelectedAppViewModel, int> move,
        Action<QuickLaunchSelectedAppViewModel> remove)
    {
        ArgumentNullException.ThrowIfNull(entry);
        PackageName = entry.PackageName;
        Name = entry.App?.DisplayName ?? entry.PackageName;
        IconPath = entry.App?.IconPath;
        IsInstalled = entry.IsInstalled;
        _move = move;
        _remove = remove;
    }

    /// <summary>Gets the Android package name.</summary>
    public string PackageName { get; }

    /// <summary>Gets the app name, or the package name of an uninstalled app.</summary>
    public string Name { get; }

    /// <summary>Gets the path of the cached app icon, if any.</summary>
    public string? IconPath { get; }

    /// <summary>Gets a value indicating whether the app icon is shown.</summary>
    public bool HasIcon => !string.IsNullOrEmpty(IconPath);

    /// <summary>Gets a value indicating whether the first letter is shown instead of an icon.</summary>
    public bool ShowsInitial => !HasIcon;

    /// <summary>Gets the first letter of the name.</summary>
    public string Initial => QuickLaunchPresentation.GetInitial(Name);

    /// <summary>Gets a value indicating whether the app is still installed.</summary>
    public bool IsInstalled { get; }

    /// <summary>Gets a value indicating whether the app is marked as uninstalled.</summary>
    public bool IsMissing => !IsInstalled;

    /// <summary>Gets the screen reader text of the move up button.</summary>
    public string MoveUpDescription => string.Format(CultureInfo.CurrentCulture, AppResources.QuickLaunchMoveUpFormat, Name);

    /// <summary>Gets the screen reader text of the move down button.</summary>
    public string MoveDownDescription => string.Format(CultureInfo.CurrentCulture, AppResources.QuickLaunchMoveDownFormat, Name);

    /// <summary>Gets the screen reader text of the remove button.</summary>
    public string RemoveDescription => string.Format(CultureInfo.CurrentCulture, AppResources.QuickLaunchRemoveFormat, Name);

    [RelayCommand]
    private void MoveUp() => _move(this, -1);

    [RelayCommand]
    private void MoveDown() => _move(this, 1);

    [RelayCommand]
    private void Remove() => _remove(this);
}
