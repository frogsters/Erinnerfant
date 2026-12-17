using Erinnerfant.Services.Phone;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Formatter marking the numbers it formatted.</summary>
internal sealed class BracketPhoneNumberFormatter : IPhoneNumberFormatter
{
    public string Format(string? phoneNumber) => $"[{phoneNumber}]";
}

/// <summary>The call screen of the own phone function (issue #97).</summary>
public sealed class Issue97InCallViewModelTests
{
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 17, 18, 0, 0, TimeSpan.Zero));
    private readonly FakeCallController _controller = new();
    private readonly OngoingCallService _calls;
    private readonly InCallViewModel _vm;
    private int _closeRequests;

    public Issue97InCallViewModelTests()
    {
        var reader = new FakeDeviceContactReader();
        var writer = new FakeDeviceContactWriter();
        var phonebook = new PhonebookService(reader, writer, new FakeContactPermissionService(reader, writer), NullLogger<PhonebookService>.Instance);
        _calls = new OngoingCallService(phonebook, new RecordingCallTracker(), _time, NullLogger<OngoingCallService>.Instance);
        _calls.Attach(_controller);
        _vm = new InCallViewModel(_calls, new BracketPhoneNumberFormatter(), new InlineUiDispatcher(), _time, NullLogger<InCallViewModel>.Instance);
        _vm.CloseRequested += (_, _) => _closeRequests++;
    }

    [Fact]
    public void ARingingCall_ShowsTheCallerWithAnswerAndReject()
    {
        _calls.Report("1", "0664 1234567", "Anna", isIncoming: true, PhoneCallState.Ringing);

        _vm.Activate();

        Assert.Equal("Anna", _vm.CallerName);
        Assert.Equal("[0664 1234567]", _vm.NumberText);
        Assert.True(_vm.HasNumberText);
        Assert.Equal("Eingehender Anruf", _vm.StatusText);
        Assert.True(_vm.IsRinging);
        Assert.False(_vm.ShowsCallControls);
        Assert.False(_vm.HasDuration);
    }

    [Fact]
    public void AnUnknownNumber_IsTheTitle_AndAWithheldOneSaysSo()
    {
        _vm.Activate();
        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Ringing);
        Assert.Equal("[0664 1234567]", _vm.CallerName);
        Assert.False(_vm.HasNumberText);

        _calls.Remove("1");
        _calls.Report("2", null, null, isIncoming: true, PhoneCallState.Ringing);
        Assert.Equal("Unbekannte Nummer", _vm.CallerName);
    }

    [Fact]
    public void Answer_GoesToThePlatform_AndTheActiveCallCountsItsTalkTime()
    {
        _calls.Report("1", "0664 1234567", "Anna", isIncoming: true, PhoneCallState.Ringing);
        _vm.Activate();

        _vm.AnswerCommand.Execute(null);
        _calls.Report("1", "0664 1234567", "Anna", isIncoming: true, PhoneCallState.Active);
        _time.Advance(TimeSpan.FromSeconds(65));

        Assert.Equal(["answer 1"], _controller.Commands);
        Assert.Equal("Verbunden", _vm.StatusText);
        Assert.True(_vm.ShowsCallControls);
        Assert.False(_vm.IsRinging);
        Assert.Equal("1:05", _vm.DurationText);
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(59, "0:59")]
    [InlineData(600, "10:00")]
    [InlineData(3_725, "1:02:05")]
    [InlineData(-3, "0:00")]
    public void Durations_AreFormattedAsClockTimes(int seconds, string expected)
    {
        Assert.Equal(expected, InCallViewModel.FormatDuration(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void Dialing_And_Holding_HaveTheirOwnStates()
    {
        _vm.Activate();
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Dialing);
        Assert.Equal("Wählt …", _vm.StatusText);
        Assert.True(_vm.ShowsCallControls);

        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Holding);
        Assert.Equal("Gehalten", _vm.StatusText);
        Assert.True(_vm.IsHolding);

        _vm.ResumeCommand.Execute(null);
        Assert.Equal("resume 1", _controller.Commands[^1]);
    }

    [Fact]
    public void Toggles_FollowTheReportedAudio()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);
        _vm.Activate();

        _vm.ToggleSpeakerCommand.Execute(null);
        _calls.ReportAudio(new CallAudioStatus(IsMuted: false, IsSpeakerOn: true));
        _vm.ToggleMuteCommand.Execute(null);
        _calls.ReportAudio(new CallAudioStatus(IsMuted: true, IsSpeakerOn: true));

        Assert.Equal(["speaker True", "mute True"], _controller.Commands);
        Assert.True(_vm.IsSpeakerOn);
        Assert.True(_vm.IsMuted);
    }

    [Fact]
    public void TheKeypad_SendsTonesAndShowsThem()
    {
        _calls.Report("1", "0800 100", null, isIncoming: false, PhoneCallState.Active);
        _vm.Activate();

        _vm.ToggleKeypadCommand.Execute(null);
        _vm.SendToneCommand.Execute("1");
        _vm.SendToneCommand.Execute("#");
        _vm.SendToneCommand.Execute("x");

        Assert.True(_vm.IsKeypadVisible);
        Assert.Equal("1#", _vm.KeypadDigits);
        Assert.Equal(["dtmf 1 1", "dtmf 1 #"], _controller.Commands);
    }

    [Fact]
    public void TheKeypad_CannotOpenWhileRinging()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Ringing);
        _vm.Activate();

        _vm.ToggleKeypadCommand.Execute(null);

        Assert.False(_vm.IsKeypadVisible);
    }

    [Fact]
    public void AFailedCommand_ShowsAMessage_AndTheNextSuccessClearsIt()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);
        _vm.Activate();

        _controller.Result = false;
        _vm.HangUpCommand.Execute(null);
        Assert.True(_vm.HasError);

        _controller.Result = true;
        _vm.HangUpCommand.Execute(null);
        Assert.False(_vm.HasError);
    }

    [Fact]
    public void WhenTheCallEnds_TheScreenSaysSo_AndAsksToCloseAMomentLater()
    {
        _calls.Report("1", "0664 1234567", "Anna", isIncoming: false, PhoneCallState.Active);
        _vm.Activate();

        _calls.Report("1", "0664 1234567", "Anna", isIncoming: false, PhoneCallState.Disconnected);
        Assert.True(_vm.IsEnded);
        Assert.Equal("Beendet", _vm.StatusText);
        Assert.Equal("Anna", _vm.CallerName);
        Assert.False(_vm.ShowsCallControls);

        _calls.Remove("1");
        _time.Advance(InCallViewModel.EndedDisplayTime - TimeSpan.FromMilliseconds(1));
        Assert.Equal(0, _closeRequests);
        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.Equal(1, _closeRequests);
    }

    [Fact]
    public void ANewCallBeforeClosing_KeepsTheScreenOpen()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);
        _vm.Activate();
        _calls.Remove("1");

        _calls.Report("2", "0664 7654321", null, isIncoming: true, PhoneCallState.Ringing);
        _time.Advance(InCallViewModel.EndedDisplayTime);

        Assert.Equal(0, _closeRequests);
        Assert.True(_vm.IsRinging);
    }

    [Fact]
    public void OpenedWithoutACall_ClosesAgain()
    {
        _vm.Activate();
        _time.Advance(InCallViewModel.EndedDisplayTime);

        Assert.Equal(1, _closeRequests);
    }

    [Fact]
    public void AfterDeactivate_ChangesAreIgnored()
    {
        _vm.Activate();
        _vm.Deactivate();

        _calls.Report("1", "0664 1234567", "Anna", isIncoming: true, PhoneCallState.Ringing);
        _time.Advance(InCallViewModel.EndedDisplayTime);

        Assert.NotEqual("Anna", _vm.CallerName);
        Assert.Equal(0, _closeRequests);
    }
}
