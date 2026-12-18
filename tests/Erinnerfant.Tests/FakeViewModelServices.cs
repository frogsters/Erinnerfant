using System.Diagnostics.CodeAnalysis;
using Erinnerfant.Models;
using Erinnerfant.Services;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Security;
using Erinnerfant.Services.Settings;
using Erinnerfant.Services.Theming;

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

    public void CheckInactivity()
    {
    }
}

internal sealed class FakeNavigation : INavigationService
{
    public int BackCount { get; private set; }

    public List<string> Visited { get; } = new();

    public List<(string Route, IDictionary<string, object>? Parameters)> Pushed { get; } = new();

    public Task GoToAsync(string route)
    {
        Visited.Add(route);
        return Task.CompletedTask;
    }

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

    public (string Title, string Message, string Accept, string Cancel)? LastConfirm { get; private set; }

    public Task<bool> ConfirmAsync(string title, string message, string accept, string cancel)
    {
        ConfirmCount++;
        LastConfirm = (title, message, accept, cancel);
        return Task.FromResult(ConfirmResult);
    }

    public List<(string Title, string Message)> Alerts { get; } = new();

    public Task AlertAsync(string title, string message, string cancel)
    {
        Alerts.Add((title, message));
        return Task.CompletedTask;
    }

    /// <summary>Gets or sets the text returned by <see cref="PromptAsync"/>; <c>null</c> cancels.</summary>
    public string? PromptResult { get; set; }

    public (string Title, string Message, string? InitialValue)? LastPrompt { get; private set; }

    public Task<string?> PromptAsync(string title, string message, string accept, string cancel, string? initialValue = null)
    {
        LastPrompt = (title, message, initialValue);
        return Task.FromResult(PromptResult);
    }

    /// <summary>Gets or sets the caption chosen by <see cref="ChooseAsync"/>; <c>null</c> cancels.</summary>
    public string? Choice { get; set; }

    public IReadOnlyList<string> LastOptions { get; private set; } = [];

    public Task<string?> ChooseAsync(string title, string cancel, IReadOnlyList<string> options)
    {
        LastOptions = options;
        return Task.FromResult(Choice);
    }
}

internal sealed class FakeFeatureFlagService : IFeatureFlagService
{
    public HashSet<string> Disabled { get; } = new(StringComparer.Ordinal);

    public event EventHandler? FlagsChanged
    {
        add { }
        remove { }
    }

    public bool IsEnabled(string featureName) => !Disabled.Contains(featureName);

    public bool IsPackageEnabled(string packageName) => true;

    public IReadOnlyList<FeaturePackageState> GetPackages() => [];

    public Task InitializeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

    public Task SetFeatureEnabledAsync(string featureName, bool isEnabled) => throw new NotSupportedException();

    public Task SetPackageEnabledAsync(string packageName, bool isEnabled) => throw new NotSupportedException();
}

internal sealed class FakeSettingsService : ISettingsService
{
    public AppSettings Current { get; private set; } = new();

    public event EventHandler<AppSettings>? Changed;

    public void Save(AppSettings settings)
    {
        Current = settings;
        Changed?.Invoke(this, settings);
    }
}

internal sealed class FakeDynamicColorProvider : IDynamicColorProvider
{
    public bool IsSupported { get; set; }

    public bool TryGetSeed([NotNullWhen(true)] out DynamicColorSeed? seed)
    {
        seed = null;
        return false;
    }
}

internal sealed class FakeSystemAccessibilityService : ISystemAccessibilityService
{
    public SystemAccessibilityState Current { get; set; } = SystemAccessibilityState.Default;

    public event EventHandler<SystemAccessibilityState>? Changed
    {
        add { }
        remove { }
    }

    public void Refresh()
    {
    }
}
