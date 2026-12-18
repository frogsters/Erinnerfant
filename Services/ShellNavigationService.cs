using Erinnerfant.Services.Home;
using Erinnerfant.Services.Navigation;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services;

/// <summary>
/// <see cref="INavigationService"/> implementation based on MAUI Shell routes.
/// </summary>
public sealed class ShellNavigationService : INavigationService
{
    private readonly INavigationHistory _history;
    private readonly IServiceProvider _services;
    private readonly ILogger<ShellNavigationService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShellNavigationService"/> class.
    /// </summary>
    public ShellNavigationService(INavigationHistory history, IServiceProvider services, ILogger<ShellNavigationService> logger)
    {
        _history = history;
        _services = services;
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
    public Task GoBackAsync()
    {
        // On a top-level page there is no sub-page to close, so it returns to the page the user came from (issue #59).
        if (Shell.Current is { } shell
            && shell.Navigation.ModalStack.Count == 0
            && shell.Navigation.NavigationStack.Count <= 1
            && _history.TakeBackTarget(shell.CurrentState?.Location?.OriginalString) is { } target)
        {
            // Back to the start page goes through the home navigation, which empties every stack (issue #147).
            if (string.Equals(target, Routes.Main, StringComparison.Ordinal)
                && _services.GetService<IHomeNavigationService>() is { } home)
            {
                return home.GoHomeAsync();
            }

            return NavigateAsync($"//{target}", parameters: null);
        }

        return NavigateAsync("..", parameters: null);
    }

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
