namespace Erinnerfant.Services.Network.Maui;

/// <summary>
/// <see cref="IConnectivityChecker"/> backed by MAUI <see cref="IConnectivity"/>.
/// </summary>
public sealed class MauiConnectivityChecker : IConnectivityChecker
{
    private readonly IConnectivity _connectivity;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiConnectivityChecker"/> class.
    /// </summary>
    public MauiConnectivityChecker(IConnectivity connectivity)
    {
        _connectivity = connectivity;
    }

    /// <inheritdoc />
    public bool HasInternetAccess => _connectivity.NetworkAccess == NetworkAccess.Internet;
}
