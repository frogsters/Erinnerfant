using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class EmergencySettingsViewModelTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FakeEmergencyDialer _dialer = new();
    private readonly FakeEmergencyPushClient _push = new() { IsConfigured = false };
    private readonly FakeAdminSession _session = new();
    private readonly FakeNavigation _navigation = new();
    private readonly EmergencySettingsViewModel _viewModel;

    public EmergencySettingsViewModelTests()
    {
        _viewModel = new EmergencySettingsViewModel(
            _db.EmergencySettings, _db.People, _dialer, _push, _session, _navigation, NullLogger<EmergencySettingsViewModel>.Instance);
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task Load_ShowsTheAdminContactsAndTheStoredSettings()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Anna", Role = PersonRole.Admin });
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyContactName = "Anna", EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = true });

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(string.Format(AppResources.EmergencyRecipientsFormat, "Anna"), _viewModel.RecipientsText);
        Assert.Equal("Anna", _viewModel.ContactName);
        Assert.Equal("+436641234567", _viewModel.PhoneNumber);
        Assert.True(_viewModel.IsAutoCallEnabled);
        Assert.Equal(AppResources.EmergencyAutoCallOn, _viewModel.AutoCallStatus);
        Assert.True(_viewModel.ShowPushHint);
    }

    [Fact]
    public async Task Load_WithoutAdmins_ExplainsHowToAddOne()
    {
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.EmergencyRecipientsNone, _viewModel.RecipientsText);
        Assert.False(_viewModel.IsAutoCallEnabled);
    }

    [Fact]
    public async Task EnablingTheAutoCall_NeedsAValidNumberAndAsksForTheCallPermission()
    {
        await _viewModel.ToggleAutoCallCommand.ExecuteAsync(null);
        Assert.False(_viewModel.IsAutoCallEnabled);
        Assert.Equal(AppResources.EmergencyPhoneRequired, _viewModel.ErrorMessage);

        _viewModel.PhoneNumber = "abc";
        await _viewModel.ToggleAutoCallCommand.ExecuteAsync(null);
        Assert.False(_viewModel.IsAutoCallEnabled);
        Assert.Equal(AppResources.EmergencyPhoneInvalid, _viewModel.ErrorMessage);

        _dialer.HasCallPermission = false;
        _viewModel.PhoneNumber = "0664 1234567";
        await _viewModel.ToggleAutoCallCommand.ExecuteAsync(null);
        Assert.True(_viewModel.IsAutoCallEnabled);
        Assert.Equal(1, _dialer.PermissionRequests);
        Assert.True(_viewModel.ShowCallPermissionHint);

        await _viewModel.ToggleAutoCallCommand.ExecuteAsync(null);
        Assert.False(_viewModel.IsAutoCallEnabled);
        Assert.False(_viewModel.ShowCallPermissionHint);
    }

    [Fact]
    public async Task Save_StoresTheNormalizedNumberAndGoesBack()
    {
        _viewModel.ContactName = "  Tochter Anna ";
        _viewModel.PhoneNumber = "+43 664 / 123 45 67";
        await _viewModel.ToggleAutoCallCommand.ExecuteAsync(null);

        await _viewModel.SaveCommand.ExecuteAsync(null);

        var settings = await _db.EmergencySettings.GetAsync();
        Assert.Equal("Tochter Anna", settings.EmergencyContactName);
        Assert.Equal("+436641234567", settings.EmergencyPhoneNumber);
        Assert.True(settings.ShouldAutoCall);
        Assert.Equal(1, _navigation.BackCount);
    }

    [Fact]
    public async Task Save_RejectsAnInvalidNumber()
    {
        _viewModel.PhoneNumber = "12";

        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.EmergencyPhoneInvalid, _viewModel.ErrorMessage);
        Assert.Null((await _db.EmergencySettings.GetAsync()).EmergencyPhoneNumber);
        Assert.Equal(0, _navigation.BackCount);
    }

    [Fact]
    public async Task Save_WithoutNumberKeepsTheAutoCallOff()
    {
        await _viewModel.SaveCommand.ExecuteAsync(null);

        var settings = await _db.EmergencySettings.GetAsync();
        Assert.False(settings.IsAutoCallEnabled);
        Assert.Null(settings.EmergencyPhoneNumber);
    }

    [Fact]
    public async Task LockedAdminTier_RefusesEveryAction()
    {
        _session.IsAdminUnlocked = false;
        _viewModel.PhoneNumber = "144";

        await _viewModel.LoadCommand.ExecuteAsync(null);
        await _viewModel.ToggleAutoCallCommand.ExecuteAsync(null);
        await _viewModel.SaveCommand.ExecuteAsync(null);

        Assert.False(_viewModel.IsAutoCallEnabled);
        Assert.Equal(0, _dialer.PermissionRequests);
        Assert.Null((await _db.EmergencySettings.GetAsync()).EmergencyPhoneNumber);
    }

    private sealed class FakeAdminSession : IAdminSessionService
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

    private sealed class FakeNavigation : INavigationService
    {
        public int BackCount { get; private set; }

        public Task GoToAsync(string route) => Task.CompletedTask;

        public Task PushAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task ReplaceAsync(string route, IDictionary<string, object>? parameters = null) => Task.CompletedTask;

        public Task GoBackAsync()
        {
            BackCount++;
            return Task.CompletedTask;
        }
    }
}
