using Erinnerfant.Services;
using Erinnerfant.Services.Security;

namespace Erinnerfant.Tests;

internal sealed class FakeAdminSession : IAdminSessionService
{
    public bool IsAdminUnlocked { get; set; } = true;

    public event EventHandler? StateChanged
    {
        add { }
        remove { }
    }

    public Task<bool> IsAdminPinConfiguredAsync() => Task.FromResult(true);

    public Task<PinVerificationResult> UnlockAsync(string adminPin) => throw new NotSupportedException();

    public Task<PinChangeResult> CreateAdminPinAndUnlockAsync(string adminPin) => throw new NotSupportedException();

    public void Lock(AdminLockReason reason) => IsAdminUnlocked = false;
}

internal sealed class FakeNavigation : INavigationService
{
    public int BackCount { get; private set; }

    public List<(string Route, IDictionary<string, object>? Parameters)> Pushed { get; } = new();

    public Task GoToAsync(string route) => Task.CompletedTask;

    public Task PushAsync(string route, IDictionary<string, object>? parameters = null)
    {
        Pushed.Add((route, parameters));
        return Task.CompletedTask;
    }

    public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

    public Task GoBackAsync()
    {
        BackCount++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;

    public int ConfirmCount { get; private set; }

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        ConfirmCount++;
        return Task.FromResult(ConfirmResult);
    }

    public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null) =>
        Task.FromResult<string?>(null);
}
