using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Emergency;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public sealed class EmergencyHelpViewModelTests
{
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero));
    private readonly FakeEmergencyHelpService _help = new();
    private readonly EmergencyHelpViewModel _viewModel;

    public EmergencyHelpViewModelTests()
    {
        _viewModel = new EmergencyHelpViewModel(_help, _time, NullLogger<EmergencyHelpViewModel>.Instance);
    }

    [Fact]
    public void Initially_ShowsOnlyTheHelpButton()
    {
        Assert.Equal(EmergencyHelpState.Idle, _viewModel.State);
        Assert.True(_viewModel.IsIdle);
        Assert.False(_viewModel.IsCountingDown);
        Assert.False(_viewModel.HasConfirmation);
    }

    [Fact]
    public async Task Tap_StartsTheUndoCountdownWithoutSending()
    {
        var request = _viewModel.RequestHelpCommand.ExecuteAsync(null);

        Assert.Equal(EmergencyHelpState.Countdown, _viewModel.State);
        Assert.True(_viewModel.IsCountingDown);
        Assert.False(_viewModel.IsIdle);
        Assert.Equal(5, _viewModel.RemainingSeconds);
        Assert.Equal(string.Format(AppResources.EmergencyCountdownFormat, 5), _viewModel.CountdownText);
        Assert.Equal(0, _help.SendCount);

        _viewModel.CancelCommand.Execute(null);
        await request;
    }

    [Fact]
    public async Task CancelDuringTheCountdown_SendsNothingAndResetsCalmly()
    {
        var request = _viewModel.RequestHelpCommand.ExecuteAsync(null);
        _time.Advance(TimeSpan.FromSeconds(2));

        _viewModel.CancelCommand.Execute(null);
        await request;
        _time.Advance(TimeSpan.FromSeconds(10));

        Assert.Equal(0, _help.SendCount);
        Assert.Equal(EmergencyHelpState.Idle, _viewModel.State);
        Assert.True(_viewModel.IsIdle);
        Assert.True(_viewModel.HasConfirmation);
        Assert.Equal(AppResources.EmergencyCancelled, _viewModel.ConfirmationText);
        Assert.False(_viewModel.IsSent);
    }

    [Fact]
    public async Task CountdownExpiry_SendsTheRequestAndConfirmsIt()
    {
        var request = _viewModel.RequestHelpCommand.ExecuteAsync(null);

        _time.Advance(_help.UndoWindow);
        await request;

        Assert.Equal(1, _help.SendCount);
        Assert.Equal(EmergencyHelpState.Done, _viewModel.State);
        Assert.True(_viewModel.HasConfirmation);
        Assert.True(_viewModel.IsSent);
        Assert.Equal(AppResources.EmergencySent, _viewModel.ConfirmationText);
        Assert.Equal(0, _viewModel.RemainingSeconds);
    }

    [Fact]
    public async Task CountdownTicks_UpdateTheRemainingSecondsAgainstTheClock()
    {
        var request = _viewModel.RequestHelpCommand.ExecuteAsync(null);

        _time.Advance(TimeSpan.FromSeconds(1));
        await WaitUntilAsync(() => _viewModel.RemainingSeconds == 4);
        _time.Advance(TimeSpan.FromSeconds(3));
        await WaitUntilAsync(() => _viewModel.RemainingSeconds == 1);

        Assert.Equal(AppResources.EmergencyCountdownOneSecond, _viewModel.CountdownText);
        Assert.Equal(0, _help.SendCount);

        _time.Advance(TimeSpan.FromSeconds(1));
        await request;
        Assert.Equal(1, _help.SendCount);
    }

    [Fact]
    public async Task SecondTapDuringTheCountdown_IsIgnored()
    {
        var first = _viewModel.RequestHelpCommand.ExecuteAsync(null);
        var second = _viewModel.RequestHelpCommand.ExecuteAsync(null);

        _time.Advance(_help.UndoWindow);
        await Task.WhenAll(first, second);

        Assert.Equal(1, _help.SendCount);
    }

    [Fact]
    public async Task TapWhileSending_IsIgnored()
    {
        _help.Pending = new TaskCompletionSource<EmergencyHelpResult>();
        var first = _viewModel.RequestHelpCommand.ExecuteAsync(null);
        _time.Advance(_help.UndoWindow);
        await WaitUntilAsync(() => _viewModel.IsSending);

        await _viewModel.RequestHelpCommand.ExecuteAsync(null);
        _help.Pending.SetResult(FakeEmergencyHelpService.Result(EmergencyAlertStatus.Sent));
        await first;

        Assert.Equal(1, _help.SendCount);
        Assert.Equal(EmergencyHelpState.Done, _viewModel.State);
    }

    [Fact]
    public async Task AfterTheConfirmation_ANewRequestCanBeStartedAndDismissResets()
    {
        await RequestAndExpireAsync();
        await RequestAndExpireAsync();

        Assert.Equal(2, _help.SendCount);

        _viewModel.DismissCommand.Execute(null);
        Assert.Equal(EmergencyHelpState.Idle, _viewModel.State);
        Assert.False(_viewModel.HasConfirmation);
    }

    [Fact]
    public async Task ZeroUndoWindow_SendsImmediately()
    {
        _help.UndoWindow = TimeSpan.Zero;

        await _viewModel.RequestHelpCommand.ExecuteAsync(null);

        Assert.Equal(1, _help.SendCount);
    }

    [Fact]
    public async Task FailingService_ShowsTheFailureInsteadOfCrashing()
    {
        _help.Failure = new InvalidOperationException("Boom");

        await RequestAndExpireAsync();

        Assert.Equal(EmergencyHelpState.Done, _viewModel.State);
        Assert.Equal(AppResources.EmergencyFailed, _viewModel.ConfirmationText);
        Assert.False(_viewModel.IsSent);
    }

    [Theory]
    [InlineData(EmergencyAlertStatus.Sent, true, false, "EmergencySent")]
    [InlineData(EmergencyAlertStatus.Sent, false, false, "EmergencySentWithoutLocation")]
    [InlineData(EmergencyAlertStatus.QueuedOffline, true, false, "EmergencyQueued")]
    [InlineData(EmergencyAlertStatus.NoRecipients, true, false, "EmergencyNoRecipients")]
    [InlineData(EmergencyAlertStatus.Failed, true, false, "EmergencyFailed")]
    [InlineData(EmergencyAlertStatus.Sent, true, true, "EmergencySent")]
    public void Confirmation_TellsWhatHappened(EmergencyAlertStatus status, bool hasLocation, bool isCallPlaced, string resource)
    {
        var result = new EmergencyHelpResult(new EmergencyDispatchResult(status, Guid.NewGuid(), 1, hasLocation), isCallPlaced);

        var text = EmergencyHelpPresentation.GetConfirmation(result);

        Assert.StartsWith(AppResources.ResourceManager.GetString(resource)!, text);
        Assert.Equal(isCallPlaced, text.EndsWith(AppResources.EmergencyCalling, StringComparison.Ordinal));
    }

    [Fact]
    public async Task RetryQueued_IsForwardedToTheService()
    {
        await _viewModel.RetryQueuedAsync();

        Assert.Equal(1, _help.RetryCount);
    }

    private async Task RequestAndExpireAsync()
    {
        var request = _viewModel.RequestHelpCommand.ExecuteAsync(null);
        _time.Advance(_help.UndoWindow);
        await request;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
        {
            await Task.Delay(5);
        }

        Assert.True(condition());
    }

    private sealed class FakeEmergencyHelpService : IEmergencyHelpService
    {
        public TimeSpan UndoWindow { get; set; } = EmergencyOptions.DefaultUndoWindow;

        public int SendCount { get; private set; }

        public int RetryCount { get; private set; }

        public Exception? Failure { get; set; }

        public TaskCompletionSource<EmergencyHelpResult>? Pending { get; set; }

        public static EmergencyHelpResult Result(EmergencyAlertStatus status) =>
            new(new EmergencyDispatchResult(status, Guid.NewGuid(), 1, HasLocation: true), IsCallPlaced: false);

        public Task<EmergencyHelpResult> SendHelpAsync()
        {
            SendCount++;
            if (Failure is not null)
            {
                return Task.FromException<EmergencyHelpResult>(Failure);
            }

            return Pending?.Task ?? Task.FromResult(Result(EmergencyAlertStatus.Sent));
        }

        public Task RetryQueuedAsync()
        {
            RetryCount++;
            return Task.CompletedTask;
        }
    }
}
