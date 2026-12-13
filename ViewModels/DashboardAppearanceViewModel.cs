using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Models;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Threading;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The appearance of the start page (issue #29): decorations and ambient background, help button style and motion.
/// Follows the settings and the system accessibility live while active, so a change in the settings shows as soon as
/// the senior returns to the start page.
/// </summary>
public sealed partial class DashboardAppearanceViewModel : ObservableObject
{
    private readonly ISettingsService _settings;
    private readonly ISystemAccessibilityService _accessibility;
    private readonly IUiDispatcher _dispatcher;
    private bool _isActive;

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(ShowDecorations),
        nameof(ShowFlatBackground),
        nameof(HelpButtonStyle),
        nameof(IsHelpProminent),
        nameof(IsHelpCompact),
        nameof(IsHelpShown),
        nameof(AnimationsEnabled),
        nameof(InteractionMode),
        nameof(ShowContactNames),
        nameof(StacksTodayActions))]
    private DashboardAppearance appearance;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardAppearanceViewModel"/> class.
    /// </summary>
    public DashboardAppearanceViewModel(ISettingsService settings, ISystemAccessibilityService accessibility, IUiDispatcher dispatcher)
    {
        _settings = settings;
        _accessibility = accessibility;
        _dispatcher = dispatcher;
        appearance = DashboardAppearance.Resolve(settings.Current, accessibility.Current);
    }

    /// <summary>Gets a value indicating whether place pictures and the ambient background are shown.</summary>
    public bool ShowDecorations => Appearance.ShowDecorations;

    /// <summary>Gets a value indicating whether the page has a flat background.</summary>
    public bool ShowFlatBackground => !ShowDecorations;

    /// <summary>Gets the help button style.</summary>
    public HelpButtonStyle HelpButtonStyle => Appearance.HelpButtonStyle;

    /// <summary>Gets a value indicating whether the red help strip is shown beneath the header.</summary>
    public bool IsHelpProminent => HelpButtonStyle == HelpButtonStyle.Prominent;

    /// <summary>Gets a value indicating whether the red "SOS" button is shown in the title bar.</summary>
    public bool IsHelpCompact => HelpButtonStyle == HelpButtonStyle.Compact;

    /// <summary>Gets a value indicating whether a help button is shown at all.</summary>
    public bool IsHelpShown => HelpButtonStyle != HelpButtonStyle.Hidden;

    /// <summary>Gets a value indicating whether header, hints and menus are animated.</summary>
    public bool AnimationsEnabled => Appearance.AnimationsEnabled;

    /// <summary>Gets how the actions menus of the tiles are opened (issue #76), independent of the simple view.</summary>
    public InteractionMode InteractionMode => Appearance.InteractionMode;

    /// <summary>Gets a value indicating whether the contact grid shows the names beneath the pictures.</summary>
    public bool ShowContactNames => Appearance.ShowContactNames;

    /// <summary>Gets a value indicating whether the buttons "Notiz" and "Tagebuch" stand one beneath the other.</summary>
    public bool StacksTodayActions => Appearance.StacksTodayActions;

    /// <summary>Reads the appearance again and follows later changes until <see cref="Deactivate"/>.</summary>
    public void Activate()
    {
        Refresh();
        if (_isActive)
        {
            return;
        }

        _isActive = true;
        _settings.Changed += OnSettingsChanged;
        _accessibility.Changed += OnAccessibilityChanged;
    }

    /// <summary>Stops following changes.</summary>
    public void Deactivate()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _settings.Changed -= OnSettingsChanged;
        _accessibility.Changed -= OnAccessibilityChanged;
    }

    /// <summary>Reads the current settings and system state.</summary>
    public void Refresh() => Appearance = DashboardAppearance.Resolve(_settings.Current, _accessibility.Current);

    private void OnSettingsChanged(object? sender, AppSettings e) => _dispatcher.Post(Refresh);

    private void OnAccessibilityChanged(object? sender, SystemAccessibilityState e) => _dispatcher.Post(Refresh);
}
