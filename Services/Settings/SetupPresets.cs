using Erinnerfant.Models;

namespace Erinnerfant.Services.Settings;

/// <summary>
/// The settings behind the choices of the setup assistant (issue #117): the four display packages and the home screen
/// modes. Values a package does not mention, such as the theme, stay as they are.
/// </summary>
public static class SetupPresets
{
    /// <summary>Gets the packages in display order, from "still fit" to "strongly supported".</summary>
    public static IReadOnlyList<DisplayPackage> Packages { get; } =
        [DisplayPackage.StillFit, DisplayPackage.LightlySupported, DisplayPackage.ClearlySupported, DisplayPackage.StronglySupported];

    /// <summary>Gets the home screen modes in display order.</summary>
    public static IReadOnlyList<HomeScreenMode> HomeScreenModes { get; } =
        [HomeScreenMode.Launcher, HomeScreenMode.Kiosk, HomeScreenMode.LauncherAndKiosk, HomeScreenMode.None];

    /// <summary>
    /// Applies <paramref name="package"/> to <paramref name="settings"/>. Packages without high contrast keep a
    /// contrast choice other than high, so the device setting or an explicit normal contrast survives.
    /// </summary>
    public static AppSettings ApplyPackage(AppSettings settings, DisplayPackage package)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var simple = IsSimple(package);
        var highContrast = package == DisplayPackage.StronglySupported;
        return settings with
        {
            TextScale = TextScaleOf(package),
            SimpleView = simple,
            ShowTamagotchi = simple ? settings.ShowTamagotchi : true,
            InteractionMode = simple ? InteractionMode.ButtonOnly : InteractionMode.Both,
            Contrast = highContrast
                ? ContrastMode.High
                : settings.Contrast == ContrastMode.High ? ContrastMode.System : settings.Contrast,
            HelpButtonStyle = HelpButtonStyle.Prominent,
        };
    }

    /// <summary>Finds the package <paramref name="settings"/> correspond to, or <see langword="null"/> after fine-tuning.</summary>
    public static DisplayPackage? MatchPackage(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        foreach (var package in Packages)
        {
            if (ApplyPackage(settings, package) == settings)
            {
                return package;
            }
        }

        return null;
    }

    /// <summary>Applies <paramref name="mode"/> to the kiosk and launcher settings.</summary>
    public static AppSettings ApplyHomeScreenMode(AppSettings settings, HomeScreenMode mode)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return settings with { EnableHomeLauncher = UsesLauncher(mode), StartInKioskMode = UsesKiosk(mode) };
    }

    /// <summary>Gets the home screen mode <paramref name="settings"/> describe.</summary>
    public static HomeScreenMode HomeScreenModeOf(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return (settings.EnableHomeLauncher, settings.StartInKioskMode) switch
        {
            (true, true) => HomeScreenMode.LauncherAndKiosk,
            (true, false) => HomeScreenMode.Launcher,
            (false, true) => HomeScreenMode.Kiosk,
            _ => HomeScreenMode.None,
        };
    }

    /// <summary>Gets a value indicating whether <paramref name="mode"/> makes Erinnerfant the home screen.</summary>
    public static bool UsesLauncher(HomeScreenMode mode) => mode is HomeScreenMode.Launcher or HomeScreenMode.LauncherAndKiosk;

    /// <summary>Gets a value indicating whether <paramref name="mode"/> pins the app on every start.</summary>
    public static bool UsesKiosk(HomeScreenMode mode) => mode is HomeScreenMode.Kiosk or HomeScreenMode.LauncherAndKiosk;

    private static bool IsSimple(DisplayPackage package) =>
        package is DisplayPackage.ClearlySupported or DisplayPackage.StronglySupported;

    private static TextScale TextScaleOf(DisplayPackage package) => package switch
    {
        DisplayPackage.StillFit => TextScale.Small,
        DisplayPackage.LightlySupported => TextScale.Normal,
        DisplayPackage.ClearlySupported => TextScale.Large,
        DisplayPackage.StronglySupported => TextScale.ExtraLarge,
        _ => throw new ArgumentOutOfRangeException(nameof(package), package, "Unknown display package"),
    };
}
