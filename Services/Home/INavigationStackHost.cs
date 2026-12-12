namespace Erinnerfant.Services.Home;

/// <summary>
/// Access to the page stacks behind <see cref="IHomeNavigationService"/>, kept apart from the shell so the reset logic
/// is testable. Members may throw; <see cref="HomeNavigationService"/> guards them.
/// </summary>
public interface INavigationStackHost
{
    /// <summary>Gets the current shell location such as <c>//MainPage</c>, or <c>null</c> while no shell is shown.</summary>
    string? CurrentLocation { get; }

    /// <summary>Closes the modal pages from the top, stopping as soon as <paramref name="mustKeep"/> returns <c>true</c>.</summary>
    /// <param name="mustKeep">Tells whether the remaining modal pages must stay, e.g. because they are the lock screen.</param>
    Task DismissModalPagesAsync(Func<bool> mustKeep);

    /// <summary>Removes the pushed sub-pages of every tab and top-level page, leaving each root page.</summary>
    Task PopAllToRootAsync();
}
