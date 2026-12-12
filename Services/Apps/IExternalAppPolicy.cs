namespace Erinnerfant.Services.Apps;

/// <summary>
/// Decides whether the UI may offer other apps (issue #52): the kiosk mode keeps the senior inside Erinnerfant, so no
/// quick-launch tile, "Apps öffnen" button or app drawer is shown while it is active. Calls, the help button, games and
/// the other internal features are not affected. Every member is safe to call and never throws.
/// </summary>
public interface IExternalAppPolicy
{
    /// <summary>Raised, possibly on a background thread, when <see cref="AreExternalAppsAllowed"/> changed.</summary>
    event EventHandler? Changed;

    /// <summary>Gets a value indicating whether other apps may be offered right now; reads the current kiosk state.</summary>
    bool AreExternalAppsAllowed { get; }
}
