using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services;

/// <summary>
/// <see cref="INavigationService"/> implementation based on MAUI Shell routes.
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
    public Task GoToAsync(string route)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        return NavigateAsync($"//{route}", parameters: null);
    }

    /// <inheritdoc />
    public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        return NavigateAsync(route, parameters);
    }

    /// <inheritdoc />
    public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(route);
        return NavigateAsync($"../{route}", parameters);
    }

    /// <inheritdoc />
    public Task GoBackAsync() => NavigateAsync("..", parameters: null);

    private async Task NavigateAsync(string location, IDictionary<string, object>? parameters)
    {
        try
        {
            Shell.Current.FlyoutIsPresented = false;
            if (parameters is null)
            {
                await Shell.Current.GoToAsync(location);
            }
            else
            {
                await Shell.Current.GoToAsync(location, parameters);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Navigation to {Location} failed", location);
            throw;
        }
    }
}
