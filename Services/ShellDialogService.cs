namespace Erinnerfant.Services;

/// <summary>
/// <see cref="IDialogService"/> showing platform alerts on the current Shell page.
/// </summary>
public sealed class ShellDialogService : IDialogService
{
    private const int MaxPromptLength = 60;

    /// <inheritdoc />
    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, accept, cancel);

    /// <inheritdoc />
    public Task AlertAsync(string title, string message, string cancel) =>
        Shell.Current.DisplayAlertAsync(title, message, cancel);

    /// <inheritdoc />
    public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null) =>
        Shell.Current.DisplayPromptAsync(title, message, accept, cancel, maxLength: MaxPromptLength, initialValue: initialValue ?? string.Empty);

    /// <inheritdoc />
    public async Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options)
    {
        var choice = await Shell.Current.DisplayActionSheetAsync(title, cancel, null, options.ToArray());
        return choice is null || choice == cancel ? null : choice;
    }
}
