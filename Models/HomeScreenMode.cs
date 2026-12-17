namespace Erinnerfant.Models;

/// <summary>
/// How Erinnerfant takes over the device, chosen in the last step of the setup assistant (issue #117). It depends on the
/// device rather than on how fit someone is, so it is not part of a <see cref="DisplayPackage"/>.
/// </summary>
/// <remarks>Values are fixed explicitly: new options are appended, so stored values never change meaning.</remarks>
public enum HomeScreenMode
{
    /// <summary>Neither: Erinnerfant stays a normal app.</summary>
    None = 0,

    /// <summary>Erinnerfant is offered as home app and becomes the home screen.</summary>
    Launcher = 1,

    /// <summary>The app pins its screen on every start, so it is not left by accident.</summary>
    Kiosk = 2,

    /// <summary>Home screen and kiosk mode together.</summary>
    LauncherAndKiosk = 3
}
