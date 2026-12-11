namespace Erinnerfant.Services;

/// <summary>
/// <see cref="IDialogService"/> showing platform alerts on the current Shell page.
/// </summary>
public sealed class ShellDialogService : IDialogService
{
    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);
}
