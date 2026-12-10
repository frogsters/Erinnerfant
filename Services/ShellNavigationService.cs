using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services;

/// <summary>
/// <see cref="INavigationService"/> implementation based on MAUI Shell absolute routes.
/// </summary>
public sealed class ShellNavigationService : INavigationService
{
    private readonly ILogger<ShellNavigationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShellNavigationService"/> class.
    /// </summary>
    public ShellNavigationService(ILogger<ShellNavigationService> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task GoToAsync(string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);

        try
        {
            Shell.Current.FlyoutIsPresented = false;
            await Shell.Current.GoToAsync($"//{route}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Navigation to {Route} failed", route);
            throw;
        }
    }
}
