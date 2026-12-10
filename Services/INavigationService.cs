namespace Erinnerfant.Services;

/// <summary>
/// Navigates between top-level pages without coupling view models to <see cref="Shell"/>.
/// </summary>
public interface INavigationService
{
    /// <summary>Navigates to the top-level page registered under <paramref name="route"/>.</summary>
    /// <param name="route">One of the <see cref="Routes"/> constants.</param>
    Task GoToAsync(string route);
}
