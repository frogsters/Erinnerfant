namespace Erinnerfant.Services;

/// <summary>
/// Navigates between pages without coupling view models to <see cref="Shell"/>.
/// </summary>
public interface INavigationService
{
    /// <summary>Navigates to the top-level page registered under <paramref name="route"/>, replacing the page stack.</summary>
    /// <param name="route">
    /// One of the top-level <see cref="Routes"/> constants, optionally followed by sub-pages such as <see cref="Routes.SettingsSetup"/>.
    /// </param>
    Task GoToAsync(string route);

    /// <summary>Opens a sub-page on top of the current page.</summary>
    /// <param name="route">One of the sub-page <see cref="Routes"/> constants.</param>
    /// <param name="parameters">Query parameters passed to the page's view model.</param>
    Task PushAsync(string route, IDictionary<string, object>? parameters = null);

    /// <summary>Replaces the current sub-page with another one.</summary>
    /// <param name="route">One of the sub-page <see cref="Routes"/> constants.</param>
    /// <param name="parameters">Query parameters passed to the page's view model.</param>
    Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null);

    /// <summary>
    /// Closes the current sub-page; on a top-level page it returns to the top-level page visited before, or the start page.
    /// </summary>
    Task GoBackAsync();
}
