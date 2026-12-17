using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>Platform call control recording every command (issue #97).</summary>
internal sealed class FakeCallController : ICallController
{
    public bool Result { get; set; } = true;

    public List<string> Commands { get; } = new();

    public bool Answer(string callId) => Record($"answer {callId}");

    public bool Reject(string callId) => Record($"reject {callId}");

    public bool HangUp(string callId) => Record($"hangup {callId}");

    public bool Resume(string callId) => Record($"resume {callId}");

    public bool SetMuted(bool muted) => Record($"mute {muted}");

    public bool SetSpeaker(bool speakerOn) => Record($"speaker {speakerOn}");

    public bool PlayDtmf(string callId, char tone) => Record($"dtmf {callId} {tone}");

    private bool Record(string command)
    {
        Commands.Add(command);
        return Result;
    }
}

/// <summary>Call tracker recording the identified calls.</summary>
internal sealed class RecordingCallTracker : ICallTracker
{
    public List<(string? Number, CallDirection Direction)> Screened { get; } = new();

    public Task OnCallScreenedAsync(string? phoneNumber, CallDirection direction)
    {
        Screened.Add((phoneNumber, direction));
        return Task.CompletedTask;
    }

    public Task OnInAppCallStartedAsync(string phoneNumber) => Task.CompletedTask;

    public Task OnCallStateChangedAsync(CallState state) => Task.CompletedTask;
}

/// <summary>The calls of Erinnerfant as the default phone app (issue #97).</summary>
public sealed class Issue97OngoingCallTests
{
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 17, 18, 0, 0, TimeSpan.Zero));
    private readonly FakeDeviceContactReader _reader = new();
    private readonly FakeDeviceContactWriter _writer = new();
    private readonly PhonebookService _phonebook;
    private readonly RecordingCallTracker _tracker = new();
    private readonly FakeCallController _controller = new();
    private readonly OngoingCallService _calls;
    private int _changes;

    public Issue97OngoingCallTests()
    {
        _phonebook = new PhonebookService(_reader, _writer, new FakeContactPermissionService(_reader, _writer), NullLogger<PhonebookService>.Instance);
        _calls = new OngoingCallService(_phonebook, _tracker, _time, NullLogger<OngoingCallService>.Instance);
        _calls.Attach(_controller);
        _calls.Changed += (_, _) => _changes++;
    }

    [Fact]
    public void ANewCall_IsShown_AndReportedToTheCallTrackerOnce()
    {
        _calls.Report("1", " 0664 1234567 ", "Anna", isIncoming: true, PhoneCallState.Ringing);
        _calls.Report("1", "0664 1234567", "Anna", isIncoming: true, PhoneCallState.Active);

        var current = Assert.IsType<OngoingCall>(_calls.Current);
        Assert.Equal("0664 1234567", current.PhoneNumber);
        Assert.Equal(PhoneCallState.Active, current.State);
        Assert.Equal([("0664 1234567", CallDirection.Incoming)], _tracker.Screened);
        Assert.Equal(2, _changes);
    }

    [Fact]
    public void AWithheldNumber_IsShownButNotTracked()
    {
        _calls.Report("1", null, null, isIncoming: true, PhoneCallState.Ringing);

        Assert.Null(_calls.Current?.PhoneNumber);
        Assert.Empty(_tracker.Screened);
    }

    [Fact]
    public async Task WithoutAName_ThePhonebookNamesTheCaller()
    {
        _reader.Contacts.Add(new DeviceContact("a", "Anna Huber", ["0664 1234567"]));
        await _phonebook.GetEntriesAsync();

        _calls.Report("1", "+43 664 1234567", null, isIncoming: false, PhoneCallState.Dialing);

        Assert.Equal("Anna Huber", _calls.Current?.ContactName);
        Assert.Equal([("+43 664 1234567", CallDirection.Outgoing)], _tracker.Screened);
    }

    [Fact]
    public void TheConnectTime_IsTheFirstTimeTheCallWasActive()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Dialing);
        Assert.Null(_calls.Current?.ConnectedAtUtc);

        _time.Advance(TimeSpan.FromSeconds(10));
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);
        var connectedAt = _calls.Current?.ConnectedAtUtc;
        _time.Advance(TimeSpan.FromSeconds(30));
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Holding);
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);

        Assert.Equal(new DateTime(2026, 12, 17, 18, 0, 10, DateTimeKind.Utc), connectedAt);
        Assert.Equal(connectedAt, _calls.Current?.ConnectedAtUtc);
    }

    [Fact]
    public void ARingingSecondCall_IsShownBeforeTheActiveOne_AndTheHeldOneComesBackAfterwards()
    {
        _calls.Report("1", "0664 1111111", null, isIncoming: false, PhoneCallState.Active);
        _time.Advance(TimeSpan.FromSeconds(5));
        _calls.Report("2", "0664 2222222", null, isIncoming: true, PhoneCallState.Ringing);
        Assert.Equal("2", _calls.Current?.Id);

        _calls.Report("1", "0664 1111111", null, isIncoming: false, PhoneCallState.Holding);
        _calls.Report("2", "0664 2222222", null, isIncoming: true, PhoneCallState.Active);
        Assert.Equal("2", _calls.Current?.Id);

        _calls.Remove("2");
        Assert.Equal("1", _calls.Current?.Id);
        Assert.Equal(PhoneCallState.Holding, _calls.Current?.State);
        Assert.True(_calls.Resume());
        Assert.Equal("resume 1", _controller.Commands[^1]);
    }

    [Fact]
    public void AnswerAndReject_OnlyWorkWhileRinging()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Ringing);
        Assert.True(_calls.Answer());

        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Active);
        Assert.False(_calls.Answer());
        Assert.False(_calls.Reject());
        Assert.True(_calls.HangUp());

        Assert.Equal(["answer 1", "hangup 1"], _controller.Commands);
    }

    [Fact]
    public void MuteAndSpeaker_ToggleTheReportedAudio()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);

        Assert.True(_calls.ToggleMute());
        _calls.ReportAudio(new CallAudioStatus(IsMuted: true, IsSpeakerOn: false));
        Assert.True(_calls.ToggleMute());
        Assert.True(_calls.ToggleSpeaker());

        Assert.Equal(["mute True", "mute False", "speaker True"], _controller.Commands);
    }

    [Theory]
    [InlineData('5', true)]
    [InlineData('*', true)]
    [InlineData('#', true)]
    [InlineData('a', false)]
    public void KeyTones_AreSentForDialableKeysOnly(char tone, bool sent)
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);

        Assert.Equal(sent, _calls.SendTone(tone));
    }

    [Fact]
    public void WithoutACall_OrWithoutTheService_NothingHappens()
    {
        Assert.False(_calls.HangUp());

        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Ringing);
        _calls.Attach(null);

        Assert.Null(_calls.Current);
        Assert.False(_calls.Answer());
        Assert.Empty(_controller.Commands);
    }

    [Fact]
    public void ARefusingPlatform_IsReportedAsFailure()
    {
        _controller.Result = false;
        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Ringing);

        Assert.False(_calls.Answer());
    }

    [Fact]
    public void RemovingTheLastCall_ResetsTheAudio()
    {
        _calls.Report("1", "0664 1234567", null, isIncoming: false, PhoneCallState.Active);
        _calls.ReportAudio(new CallAudioStatus(true, true));

        _calls.Remove("1");

        Assert.Null(_calls.Current);
        Assert.Equal(CallAudioStatus.Default, _calls.Audio);
    }

    [Fact]
    public void ASubscriberThatThrows_DoesNotBreakTheReport()
    {
        _calls.Changed += (_, _) => throw new InvalidOperationException("UI gone");

        _calls.Report("1", "0664 1234567", null, isIncoming: true, PhoneCallState.Ringing);

        Assert.NotNull(_calls.Current);
    }
}
