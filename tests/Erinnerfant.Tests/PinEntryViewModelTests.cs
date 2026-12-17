using Erinnerfant.Services;
using Erinnerfant.Services.Security;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The PIN keypad shows the complete entry, keeps fast digits and counts a lockout down (issue #109).</summary>
public sealed class PinEntryViewModelTests
{
    private const string AdminPin = "2580";

    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 17, 9, 0, 0, TimeSpan.Zero));
    private readonly SecurityService _security;
    private readonly AdminSessionService _session;
    private readonly FakeNavigation _navigation = new();

    public PinEntryViewModelTests()
    {
        _security = new SecurityService(new Pbkdf2PinHasher(iterations: 1_000), new InMemorySecureKeyValueStore(), new FakeBiometricAuthService(), _time, NullLogger<SecurityService>.Instance);
        _session = new AdminSessionService(_security, new UserActivityMonitor(_time), _time, NullLogger<AdminSessionService>.Instance);
    }

    [Fact]
    public async Task FourthDigit_ShowsAllDotsUntilTheEntryIsHandled()
    {
        var viewModel = CreateViewModel(PinEntryMode.CreateAdminPin);
        await TypeAsync(viewModel, "123");

        var fourth = viewModel.EnterDigitCommand.ExecuteAsync("4");

        Assert.All(viewModel.Dots, dot => Assert.True(dot.IsFilled));
        _time.Advance(PinEntryViewModel.CompletedEntryDisplayTime);
        await fourth;
        Assert.All(viewModel.Dots, dot => Assert.False(dot.IsFilled));
    }

    [Fact]
    public async Task DigitsTypedDuringTheCheck_AreKeptForTheNextEntry()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        var viewModel = CreateViewModel(PinEntryMode.UnlockAdmin);
        await TypeAsync(viewModel, "111");

        var check = viewModel.EnterDigitCommand.ExecuteAsync("1");
        await viewModel.EnterDigitCommand.ExecuteAsync("2");
        await viewModel.EnterDigitCommand.ExecuteAsync("5");
        _time.Advance(PinEntryViewModel.CompletedEntryDisplayTime);
        await check;

        Assert.Equal(2, viewModel.Dots.Count(dot => dot.IsFilled));
        Assert.False(_session.IsAdminUnlocked);

        await CompleteAsync(viewModel, "80");
        Assert.True(_session.IsAdminUnlocked);
        Assert.Contains(Routes.Settings, _navigation.Visited);
    }

    [Fact]
    public async Task WrongPin_TellsAboutTheComingLockout()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        var viewModel = CreateViewModel(PinEntryMode.UnlockAdmin);

        await CompleteAsync(viewModel, "0000");

        Assert.Equal("Der PIN stimmt nicht. Noch 4 Versuche, danach ist die Eingabe 30 Sekunden gesperrt.", viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Lockout_DisablesTheKeypadAndCountsDown()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        var viewModel = CreateViewModel(PinEntryMode.UnlockAdmin);

        for (var attempt = 0; attempt < PinPolicy.MaxFailedAttempts; attempt++)
        {
            await CompleteAsync(viewModel, "0000");
        }

        Assert.True(viewModel.IsLockedOut);
        Assert.False(viewModel.EnterDigitCommand.CanExecute("1"));
        Assert.Equal("Zu viele falsche Versuche. Die Eingabe ist noch 30 Sekunden gesperrt.", viewModel.ErrorMessage);

        await viewModel.EnterDigitCommand.ExecuteAsync("1");
        Assert.All(viewModel.Dots, dot => Assert.False(dot.IsFilled));

        _time.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("Zu viele falsche Versuche. Die Eingabe ist noch 29 Sekunden gesperrt.", viewModel.ErrorMessage);

        for (var second = 0; second < 30; second++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
        }

        Assert.False(viewModel.IsLockedOut);
        Assert.True(viewModel.EnterDigitCommand.CanExecute("1"));
        Assert.Null(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task Load_ShowsALockoutThatIsStillRunning()
    {
        await _security.SetPinAsync(PinKind.Admin, AdminPin);
        for (var attempt = 0; attempt < PinPolicy.MaxFailedAttempts; attempt++)
        {
            await _security.VerifyPinAsync(PinKind.Admin, "0000");
        }

        _time.Jump(TimeSpan.FromSeconds(10));
        var viewModel = CreateViewModel(PinEntryMode.UnlockAdmin);
        await viewModel.LoadCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsLockedOut);
        Assert.Equal("Zu viele falsche Versuche. Die Eingabe ist noch 20 Sekunden gesperrt.", viewModel.ErrorMessage);
    }

    [Theory]
    [InlineData(PinEntryMode.UnlockUser, false)]
    [InlineData(PinEntryMode.UnlockAdmin, true)]
    [InlineData(PinEntryMode.CreateAdminPin, true)]
    [InlineData(PinEntryMode.ChangeAdminPin, true)]
    [InlineData(PinEntryMode.SetUserPin, true)]
    public void CaregiverEntry_IsEveryModeButTheUserLock(PinEntryMode mode, bool expected)
    {
        Assert.Equal(expected, CreateViewModel(mode).IsCaregiverEntry);
    }

    private PinEntryViewModel CreateViewModel(PinEntryMode mode)
    {
        var userLock = new UserLockService(_security, new FakeBiometricAuthService(), NullLogger<UserLockService>.Instance);
        var viewModel = new PinEntryViewModel(_session, _security, userLock, _navigation, new InlineUiDispatcher(), _time, NullLogger<PinEntryViewModel>.Instance);
        viewModel.Configure(mode);
        return viewModel;
    }

    private static async Task TypeAsync(PinEntryViewModel viewModel, string digits)
    {
        foreach (var digit in digits)
        {
            await viewModel.EnterDigitCommand.ExecuteAsync(digit.ToString());
        }
    }

    /// <summary>Types the digits; the last one completes an entry, whose minimum display time is let pass.</summary>
    private async Task CompleteAsync(PinEntryViewModel viewModel, string digits)
    {
        await TypeAsync(viewModel, digits[..^1]);
        var last = viewModel.EnterDigitCommand.ExecuteAsync(digits[^1].ToString());
        _time.Advance(PinEntryViewModel.CompletedEntryDisplayTime);
        await last;
    }
}
