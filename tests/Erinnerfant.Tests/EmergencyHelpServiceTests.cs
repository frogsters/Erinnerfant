using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Emergency;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class EmergencyHelpServiceTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FakeEmergencyPushClient _push = new();
    private readonly FakeEmergencyLocationProvider _location = new();
    private readonly FakeEmergencyDialer _dialer = new();
    private readonly EmergencyOptions _options = new() { LocationTimeout = TimeSpan.FromSeconds(3) };
    private readonly EmergencyHelpService _service;

    public EmergencyHelpServiceTests()
    {
        var dispatcher = new EmergencyAlertDispatcher(
            _db.People, _db.EmergencyAlerts, _push, new FakeConnectivityChecker(), _options,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero)), NullLogger<EmergencyAlertDispatcher>.Instance);
        _service = new EmergencyHelpService(
            _location, dispatcher, _db.EmergencySettings, _dialer, _db.People, _options, NullLogger<EmergencyHelpService>.Instance, new UnsupportedEmergencySmsSender());
    }

    public async Task InitializeAsync()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true });
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Anna", Role = PersonRole.Admin });
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public async Task SendHelp_LocatesWithTheConfiguredTimeoutAndSendsTheNamedMessage()
    {
        var result = await _service.SendHelpAsync();

        Assert.Equal(EmergencyAlertStatus.Sent, result.Dispatch.Status);
        Assert.True(result.Dispatch.HasLocation);
        Assert.Equal(TimeSpan.FromSeconds(3), Assert.Single(_location.Requests));
        Assert.Equal(string.Format(AppResources.EmergencyAlertMessageWithName, "Maria"), Assert.Single(_push.Sent).Message);
        Assert.False(result.IsCallPlaced);
    }

    [Fact]
    public async Task SendHelp_WhenLocatingFails_SendsWithoutLocation()
    {
        _location.Failure = new InvalidOperationException("GPS off");

        var result = await _service.SendHelpAsync();

        Assert.Equal(EmergencyAlertStatus.Sent, result.Dispatch.Status);
        Assert.False(result.Dispatch.HasLocation);
    }

    [Fact]
    public async Task SendHelp_WithAutoCallEnabledAndANumber_CallsTheFirstEmergencyContact()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = true });

        var result = await _service.SendHelpAsync();

        Assert.True(result.IsCallPlaced);
        Assert.Equal("+436641234567", Assert.Single(_dialer.Calls));
        Assert.True((await _db.EmergencyAlerts.GetAsync(result.Dispatch.AlertId))?.IsCallPlaced);
    }

    [Fact]
    public async Task SendHelp_CallsEvenWhenTheRequestIsQueuedOffline()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "144", IsAutoCallEnabled = true });
        _push.IsConfigured = false;

        var result = await _service.SendHelpAsync();

        Assert.Equal(EmergencyAlertStatus.QueuedOffline, result.Dispatch.Status);
        Assert.NotNull(await _db.EmergencyAlerts.GetAsync(result.Dispatch.AlertId));
        Assert.Single(_dialer.Calls);
    }

    [Fact]
    public async Task SendHelp_WithAutoCallDisabled_DoesNotCall()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = false });

        var result = await _service.SendHelpAsync();

        Assert.False(result.IsCallPlaced);
        Assert.Empty(_dialer.Calls);
    }

    [Fact]
    public async Task SendHelp_WithAutoCallButWithoutNumber_DoesNotCall()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { IsAutoCallEnabled = true });

        var result = await _service.SendHelpAsync();

        Assert.False(result.IsCallPlaced);
        Assert.Empty(_dialer.Calls);
    }

    [Fact]
    public async Task SendHelp_WhenTheDialerCannotCall_ReportsNoCall()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "112", IsAutoCallEnabled = true });
        _dialer.CanCall = false;

        var result = await _service.SendHelpAsync();

        Assert.False(result.IsCallPlaced);
        Assert.False((await _db.EmergencyAlerts.GetAsync(result.Dispatch.AlertId))?.IsCallPlaced);
    }

    [Fact]
    public void UndoWindow_ComesFromTheOptions()
    {
        Assert.Equal(EmergencyOptions.DefaultUndoWindow, _service.UndoWindow);
        Assert.Equal(TimeSpan.FromSeconds(5), EmergencyOptions.DefaultUndoWindow);
    }
}
