namespace Erinnerfant.Services.Demo;

/// <summary>
/// The demo mode of the caregiver area (issue #33): while it is on, the elephant's window, the visitor animals and the
/// start page hints run in minutes and seconds instead of hours and days, so the whole flow can be shown live.
/// </summary>
public interface IDemoModeService
{
    /// <summary>Gets a value indicating whether the demo mode is on.</summary>
    bool IsEnabled { get; }

    /// <summary>Raised with the new state after the demo mode was switched on or off; may be raised on any thread.</summary>
    event EventHandler<bool>? Changed;
}
