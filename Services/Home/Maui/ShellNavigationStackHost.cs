using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Home.Maui;

/// <summary>
/// <see cref="INavigationStackHost"/> reading and emptying the stacks of <see cref="Shell.Current"/>.
/// </summary>
public sealed class ShellNavigationStackHost : INavigationStackHost
{
    private readonly ILogger<ShellNavigationStackHost> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ShellNavigationStackHost"/> class.
    /// </summary>
    public ShellNavigationStackHost(ILogger<ShellNavigationStackHost> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public string? CurrentLocation => Shell.Current?.CurrentState?.Location?.OriginalString;

    /// <inheritdoc />
    public async Task DismissModalPagesAsync(Func<bool> mustKeep)
    {
        if (Shell.Current?.Navigation is not { } navigation)
        {
            return;
        }

        while (navigation.ModalStack.Count > 0 && !mustKeep())
        {
            await navigation.PopModalAsync(animated: false);
        }
    }

    /// <inheritdoc />
    public async Task PopAllToRootAsync()
    {
        if (Shell.Current is not { } shell)
        {
            return;
        }

        foreach (var item in shell.Items)
        {
            foreach (var section in item.Items)
            {
                if (section.Navigation.NavigationStack.Count <= 1)
                {
                    continue;
                }

                // A tab that cannot be emptied must not keep the others from being reset.
                try
                {
                    await section.Navigation.PopToRootAsync(animated: false);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Emptying the page stack of {Section} failed", section.Route);
                }
            }
        }
    }
}
