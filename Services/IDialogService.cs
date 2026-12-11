namespace Erinnerfant.Services;

/// <summary>
/// Shows simple modal dialogs without coupling view models to pages.
/// </summary>
public interface IDialogService
{
    /// <summary>Asks the user to confirm an action.</summary>
    /// <param name="title">Dialog title.</param>
    /// <param name="message">Question to confirm.</param>
    /// <param name="accept">Caption of the confirming button.</param>
    /// <param name="cancel">Caption of the cancelling button.</param>
    /// <returns><c>true</c> if the user confirmed.</returns>
    Task<bool> ConfirmAsync(string title, string message, string accept, string cancel);

    /// <summary>Shows a message with a single button to close it.</summary>
    /// <param name="title">Dialog title.</param>
    /// <param name="message">The message.</param>
    /// <param name="cancel">Caption of the closing button.</param>
    Task AlertAsync(string title, string message, string cancel);

    /// <summary>Asks the user to enter a short text.</summary>
    /// <param name="title">Dialog title.</param>
    /// <param name="message">Explanation of what to enter.</param>
    /// <param name="accept">Caption of the confirming button.</param>
    /// <param name="cancel">Caption of the cancelling button.</param>
    /// <param name="initialValue">Text the input starts with.</param>
    /// <returns>The entered text, or <c>null</c> if the user cancelled.</returns>
    Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null);

    /// <summary>Lets the user choose one of a few actions, e.g. the secondary actions of a widget.</summary>
    /// <param name="title">Dialog title.</param>
    /// <param name="cancel">Caption of the cancelling button.</param>
    /// <param name="options">Captions of the actions in display order.</param>
    /// <returns>The chosen caption, or <c>null</c> if the user cancelled.</returns>
    Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options);
}
