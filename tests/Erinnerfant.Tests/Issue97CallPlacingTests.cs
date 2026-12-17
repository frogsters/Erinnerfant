using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Default phone app role with settable answers (issue #97).</summary>
internal sealed class FakeDefaultDialerService : IDefaultDialerService
{
    public bool IsSupported { get; set; } = true;

    public bool IsDefaultDialer { get; set; }

    public bool GrantOnRequest { get; set; } = true;

    public int Requests { get; private set; }

    public int SettingsOpened { get; private set; }

    public Task<bool> RequestDefaultDialerAsync()
    {
        Requests++;
        IsDefaultDialer |= GrantOnRequest;
        return Task.FromResult(IsDefaultDialer);
    }

    public Task<bool> OpenDefaultAppsSettingsAsync()
    {
        SettingsOpened++;
        return Task.FromResult(true);
    }
}

/// <summary>Telephony service recording the placed calls.</summary>
internal sealed class FakeInAppCallPlacer : IInAppCallPlacer
{
    public bool Result { get; set; } = true;

    public List<string> Placed { get; } = new();

    public Task<bool> PlaceCallAsync(string phoneNumber)
    {
        Placed.Add(phoneNumber);
        return Task.FromResult(Result);
    }
}

/// <summary>Calls stay inside Erinnerfant while it is the default phone app (issue #97).</summary>
public sealed class Issue97CallPlacingTests
{
    private readonly FakeDefaultDialerService _role = new();
    private readonly FakeInAppCallPlacer _placer = new();
    private readonly FakeEmergencyDialer _fallback = new();
    private readonly InAppPreferringCallLauncher _launcher;

    public Issue97CallPlacingTests()
    {
        _launcher = new InAppPreferringCallLauncher(_role, _placer, _fallback, NullLogger<InAppPreferringCallLauncher>.Instance);
    }

    [Fact]
    public async Task AsDefaultPhoneApp_TheCallIsPlacedInTheOwnCallScreen()
    {
        _role.IsDefaultDialer = true;

        Assert.True(await _launcher.CallAsync("0664 1234567"));

        Assert.Equal(["0664 1234567"], _placer.Placed);
        Assert.Empty(_fallback.Calls);
        Assert.Equal(1, _fallback.PermissionRequests);
    }

    [Fact]
    public async Task WithoutTheRole_TheCallGoesThroughThePhoneAppAsBefore()
    {
        Assert.True(await _launcher.CallAsync("0664 1234567"));

        Assert.Empty(_placer.Placed);
        Assert.Equal(["0664 1234567"], _fallback.Calls);
        Assert.Equal(0, _fallback.PermissionRequests);
    }

    [Fact]
    public async Task WhenTheCallPermissionIsRefused_ThePhoneAppIsTheFallback()
    {
        _role.IsDefaultDialer = true;
        _fallback.HasCallPermission = false;

        Assert.True(await _launcher.CallAsync("0664 1234567"));

        Assert.Empty(_placer.Placed);
        Assert.Equal(["0664 1234567"], _fallback.Calls);
    }

    [Fact]
    public async Task WhenPlacingFails_ThePhoneAppIsTheFallback()
    {
        _role.IsDefaultDialer = true;
        _placer.Result = false;

        Assert.True(await _launcher.CallAsync("0664 1234567"));

        Assert.Equal(["0664 1234567"], _fallback.Calls);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public async Task AnEmptyNumber_StartsNothing(string number)
    {
        _role.IsDefaultDialer = true;

        Assert.False(await _launcher.CallAsync(number));

        Assert.Empty(_placer.Placed);
        Assert.Empty(_fallback.Calls);
    }
}
