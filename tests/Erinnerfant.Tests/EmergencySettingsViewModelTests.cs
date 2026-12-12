using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services;
using Erinnerfant.Services.Emergency;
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
    private readonly FakeEmergencySmsSender _sms = new();
    private readonly FakeEmergencyLocationProvider _location = new();
    private readonly FakeAppSettingsLauncher _appSettings = new();
    private readonly EmergencySettingsViewModel _viewModel;

    public EmergencySettingsViewModelTests()
    {
        _viewModel = new EmergencySettingsViewModel(
            _db.EmergencySettings, _db.People, _dialer, _push, _session, _navigation, NullLogger<EmergencySettingsViewModel>.Instance,
            _sms, _location, _appSettings, new EmergencyOptions { LocationTimeout = TimeSpan.FromSeconds(2) });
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

    [Fact]
    public async Task Load_WithPermission_ShowsTheGrantedStatus()
    {
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(EmergencySmsAvailability.Ready, _viewModel.SmsAvailability);
        Assert.Equal(AppResources.EmergencySmsStatusGranted, _viewModel.SmsStatusText);
        Assert.True(_viewModel.IsSmsReady);
        Assert.False(_viewModel.IsSmsPermissionMissing);
    }

    [Fact]
    public async Task Load_WithoutPermission_WarnsThatNoLocationMessageGoesOut()
    {
        _sms.HasPermission = false;

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.EmergencySmsStatusMissing, _viewModel.SmsStatusText);
        Assert.True(_viewModel.IsSmsPermissionMissing);
        Assert.False(_viewModel.IsSmsStatusCalm);
    }

    [Fact]
    public async Task Load_WithoutTelephony_ReportsUnsupportedAndDisablesTheTest()
    {
        _sms.IsSupported = false;
        _viewModel.PhoneNumber = "+436641234567";

        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.EmergencySmsStatusUnsupported, _viewModel.SmsStatusText);
        Assert.False(_viewModel.IsSmsPermissionMissing);
        Assert.False(_viewModel.SendTestSmsCommand.CanExecute(null));
    }

    [Fact]
    public async Task Load_AfterReturningFromTheAppSettings_ShowsTheReleasedPermission()
    {
        _sms.HasPermission = false;
        await _viewModel.LoadCommand.ExecuteAsync(null);

        _sms.HasPermission = true;
        await _viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(_viewModel.IsSmsReady);
        Assert.False(_viewModel.ShowSmsRestrictedSettingsHint);
    }

    [Fact]
    public async Task RequestSmsPermission_WhenGranted_ShowsTheGrantedStatus()
    {
        _sms.HasPermission = false;
        _sms.GrantsOnRequest = true;

        await _viewModel.RequestSmsPermissionCommand.ExecuteAsync(null);

        Assert.Equal(1, _sms.PermissionRequests);
        Assert.True(_viewModel.IsSmsReady);
        Assert.False(_viewModel.ShowSmsRestrictedSettingsHint);
    }

    [Fact]
    public async Task RequestSmsPermission_WhenDenied_ExplainsTheRestrictedSettings()
    {
        _sms.HasPermission = false;

        await _viewModel.RequestSmsPermissionCommand.ExecuteAsync(null);

        Assert.True(_viewModel.IsSmsPermissionMissing);
        Assert.True(_viewModel.ShowSmsRestrictedSettingsHint);
    }

    [Fact]
    public async Task OpenAppSettings_OpensTheSystemPage()
    {
        await _viewModel.OpenAppSettingsCommand.ExecuteAsync(null);

        Assert.Equal(1, _appSettings.Opened);
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public async Task OpenAppSettings_WhenItFails_ShowsAnError()
    {
        _appSettings.CanOpen = false;

        await _viewModel.OpenAppSettingsCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.EmergencySmsOpenAppSettingsFailed, _viewModel.ErrorMessage);
    }

    [Fact]
    public async Task TestSms_WithPosition_SendsAMarkedMessageWithTheMapLink()
    {
        _viewModel.PhoneNumber = "+43 664 123 45 67";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        var (number, text) = Assert.Single(_sms.Sent);
        Assert.Equal("+436641234567", number);
        Assert.StartsWith("[Test]", text, StringComparison.Ordinal);
        Assert.Contains("https://maps.google.com/?q=48.2082,16.3738", text, StringComparison.Ordinal);
        Assert.Equal(TimeSpan.FromSeconds(2), Assert.Single(_location.Requests));
        Assert.Equal(string.Format(AppResources.EmergencyTestSmsSentWithLocationFormat, "+436641234567"), _viewModel.TestSmsResult);
    }

    [Fact]
    public async Task TestSms_WithoutPosition_SendsWithoutLinkAndSaysSo()
    {
        _location.Failure = new InvalidOperationException("GPS off");
        _viewModel.PhoneNumber = "144";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        Assert.DoesNotContain("maps.google.com", Assert.Single(_sms.Sent).Text, StringComparison.Ordinal);
        Assert.Equal(string.Format(AppResources.EmergencyTestSmsSentWithoutLocationFormat, "144"), _viewModel.TestSmsResult);
    }

    [Fact]
    public async Task TestSms_Unconfirmed_AddsTheHintToCheckTheRecipient()
    {
        _sms.Result = new EmergencySmsSendResult(EmergencySmsSendStatus.HandedToSystem);
        _viewModel.PhoneNumber = "144";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        Assert.EndsWith(AppResources.EmergencyTestSmsUnconfirmed, _viewModel.TestSmsResult, StringComparison.Ordinal);
    }

    [Fact]
    public async Task TestSms_WithoutPermission_SendsNothingAndAsksToRelease()
    {
        _sms.HasPermission = false;
        _viewModel.PhoneNumber = "144";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        Assert.Empty(_sms.Sent);
        Assert.Equal(AppResources.EmergencyTestSmsPermissionMissing, _viewModel.TestSmsResult);
        Assert.True(_viewModel.IsSmsPermissionMissing);
    }

    [Theory]
    [InlineData(EmergencySmsSendStatus.Failed, null)]
    [InlineData(EmergencySmsSendStatus.Failed, 1)]
    [InlineData(EmergencySmsSendStatus.NoService, 4)]
    public async Task TestSms_WhenSendingFails_TellsWhy(EmergencySmsSendStatus status, int? errorCode)
    {
        _sms.Result = new EmergencySmsSendResult(status, errorCode);
        _viewModel.PhoneNumber = "144";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        var expected = status == EmergencySmsSendStatus.NoService
            ? AppResources.EmergencyTestSmsNoService
            : errorCode is null ? AppResources.EmergencyTestSmsFailed : string.Format(AppResources.EmergencyTestSmsFailedWithCodeFormat, errorCode);
        Assert.Equal(expected, _viewModel.TestSmsResult);
    }

    [Fact]
    public async Task TestSms_WhenTheSenderThrows_ReportsAFailure()
    {
        _sms.Throws = true;
        _viewModel.PhoneNumber = "144";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        Assert.Equal(AppResources.EmergencyTestSmsFailed, _viewModel.TestSmsResult);
        Assert.False(_viewModel.HasError);
    }

    [Fact]
    public async Task TestSms_NeedsANumber()
    {
        Assert.False(_viewModel.SendTestSmsCommand.CanExecute(null));

        _viewModel.PhoneNumber = "abc";
        Assert.True(_viewModel.SendTestSmsCommand.CanExecute(null));
        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);

        Assert.Empty(_sms.Sent);
        Assert.Equal(AppResources.EmergencyPhoneInvalid, _viewModel.TestSmsResult);
    }

    [Fact]
    public async Task LockedAdminTier_SendsNoTestMessage()
    {
        _session.IsAdminUnlocked = false;
        _viewModel.PhoneNumber = "144";

        await _viewModel.SendTestSmsCommand.ExecuteAsync(null);
        await _viewModel.RequestSmsPermissionCommand.ExecuteAsync(null);
        await _viewModel.OpenAppSettingsCommand.ExecuteAsync(null);

        Assert.Empty(_sms.Sent);
        Assert.Equal(0, _sms.PermissionRequests);
        Assert.Equal(0, _appSettings.Opened);
    }
}

/// <summary>An app settings launcher counting the opened pages.</summary>
internal sealed class FakeAppSettingsLauncher : Erinnerfant.Services.Settings.IAppSettingsLauncher
{
    public bool CanOpen { get; set; } = true;

    public int Opened { get; private set; }

    public Task<bool> OpenAsync()
    {
        if (CanOpen)
        {
            Opened++;
        }

        return Task.FromResult(CanOpen);
    }
}
