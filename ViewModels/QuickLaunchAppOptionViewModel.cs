using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One installed app in the quick-launch settings (issue #38); the switch adds it to or removes it from the start page.
/// </summary>
public sealed partial class QuickLaunchAppOptionViewModel : ObservableObject
{
    private readonly Action<QuickLaunchAppOptionViewModel> _changed;
    private bool _silent;

    [ObservableProperty]
    private bool isSelected;

    /// <summary>
    /// Initializes a new instance of the <see cref="QuickLaunchAppOptionViewModel"/> class.
    /// </summary>
    /// <param name="app">The installed app.</param>
    /// <param name="isSelected">Whether it is chosen.</param>
    /// <param name="changed">Called whenever the admin changes the choice.</param>
    public QuickLaunchAppOptionViewModel(InstalledAppInfo app, bool isSelected, Action<QuickLaunchAppOptionViewModel> changed)
    {
        ArgumentNullException.ThrowIfNull(app);
        App = app;
        this.isSelected = isSelected;
        _changed = changed;
    }

    /// <summary>Gets the installed app.</summary>
    public InstalledAppInfo App { get; }

    /// <summary>Gets the Android package name.</summary>
    public string PackageName => App.PackageName;

    /// <summary>Gets the app name.</summary>
    public string Name => App.DisplayName;

    /// <summary>Gets the path of the cached app icon, if any.</summary>
    public string? IconPath => App.IconPath;

    /// <summary>Gets a value indicating whether the app icon is shown.</summary>
    public bool HasIcon => App.HasIcon;

    /// <summary>Gets a value indicating whether the first letter is shown instead of an icon.</summary>
    public bool ShowsInitial => !HasIcon;

    /// <summary>Gets the first letter of the name.</summary>
    public string Initial => QuickLaunchPresentation.GetInitial(Name);

    /// <summary>Gets a value indicating whether the app matches <paramref name="search"/> by name or package.</summary>
    public bool Matches(string? search) =>
        string.IsNullOrWhiteSpace(search)
        || Name.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase)
        || PackageName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase);

    /// <summary>Sets the choice without reporting it as a change of the admin.</summary>
    public void SetSilently(bool value)
    {
        _silent = true;
        IsSelected = value;
        _silent = false;
    }

    partial void OnIsSelectedChanged(bool value)
    {
        if (!_silent)
        {
            _changed(this);
        }
    }
}
