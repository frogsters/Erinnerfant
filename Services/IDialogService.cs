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
}
