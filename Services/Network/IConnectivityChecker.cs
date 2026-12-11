namespace Erinnerfant.Services.Network;

/// <summary>
/// Reports whether the device currently has internet access, without coupling services to MAUI.
/// </summary>
public interface IConnectivityChecker
{
    /// <summary>Gets a value indicating whether the device can currently reach the internet.</summary>
    bool HasInternetAccess { get; }
}
