namespace Erinnerfant.Services.Calls;

/// <summary>
/// Opens the phone app of the device with an empty keypad, e.g. from the phone tile of the start page (issue #97), or with
/// its list of recent calls (issue #116).
/// </summary>
public interface IDeviceDialerLauncher
{
    /// <summary>Opens the default phone app without a number. Never throws.</summary>
    /// <returns><c>true</c> if the phone app was started.</returns>
    Task<bool> OpenDialerAsync();

    /// <summary>Opens the list of recent calls of the default phone app, e.g. from the missed-call hint (issue #116). Never throws.</summary>
    /// <returns><c>true</c> if the phone app was started.</returns>
    Task<bool> OpenCallHistoryAsync();
}
