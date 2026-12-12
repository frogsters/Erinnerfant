using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Demo;
using Erinnerfant.Services.Emergency;
using Erinnerfant.Services.Gamification;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>A demo mode switched by the test.</summary>
internal sealed class FakeDemoModeService : IDemoModeService
{
    private bool _isEnabled;

    public event EventHandler<bool>? Changed;

    public bool IsEnabled
    {
        get => _isEnabled;
        set
        {
            _isEnabled = value;
            Changed?.Invoke(this, value);
        }
    }
}

/// <summary>A text message sender recording what was sent.</summary>
internal sealed class FakeEmergencySmsSender : IEmergencySmsSender
{
    public bool IsSupported { get; set; } = true;

    public bool HasPermission { get; set; } = true;

    public bool GrantsOnRequest { get; set; }

    public int PermissionRequests { get; private set; }

    public bool Throws { get; set; }

    public bool Hangs { get; set; }

    /// <summary>When set, sending waits for it, like a slow network.</summary>
    public TaskCompletionSource? Gate { get; set; }

    public EmergencySmsSendResult Result { get; set; } = new(EmergencySmsSendStatus.Sent);

    public List<(string Number, string Text)> Sent { get; } = new();

    public Task<bool> RequestPermissionAsync()
    {
        PermissionRequests++;
        HasPermission |= GrantsOnRequest;
        return Task.FromResult(HasPermission);
    }

    public async Task<EmergencySmsSendResult> SendAsync(string phoneNumber, string text, CancellationToken cancellationToken = default)
    {
        if (Throws)
        {
            throw new InvalidOperationException("No network.");
        }

        if (Hangs)
        {
            return await new TaskCompletionSource<EmergencySmsSendResult>().Task;
        }

        Sent.Add((phoneNumber, text));
        if (Gate is not null)
        {
            await Gate.Task;
        }

        return Result;
    }
}

public sealed class CallNoteReminderServiceTests
{
    private readonly FakeCallNotificationService _system = new();
    private readonly FakeSettingsService _settings = new();
    private readonly CardService _cards = new(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), TimeProvider.System, NullLogger<CardService>.Instance);
    private readonly CallNoteReminderService _service;
    private readonly CallRecord _call = new() { Id = Guid.NewGuid(), DurationSeconds = 120, TimestampUtc = DateTime.UtcNow };

    public CallNoteReminderServiceTests()
    {
        _service = new CallNoteReminderService(_system, _cards, _settings, NullLogger<CallNoteReminderService>.Instance);
    }

    [Fact]
    public async Task Both_ShowsTheNotificationAndTheCard()
    {
        await _service.ShowCallNoteRequestAsync(_call, "Anna");

        Assert.Single(_system.Shown);
        var card = Assert.Single(await _cards.GetVisibleCardsAsync());
        Assert.Equal(ProactiveCardType.CallNote, card.CardType);
        Assert.Contains("Anna", card.Title, StringComparison.Ordinal);
        Assert.Equal(ProactiveCardAction.Navigate, card.PrimaryAction);
        Assert.Contains(_call.Id.ToString("D"), card.PrimaryActionPayload, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NotificationOnly_PublishesNoCard()
    {
        _settings.Save(new AppSettings(CallNoteReminderChannel: CallNoteReminderChannel.AndroidNotificationOnly));

        await _service.ShowCallNoteRequestAsync(_call, "Anna");

        Assert.Single(_system.Shown);
        Assert.Empty(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task CardOnly_NeedsNoNotificationPermission()
    {
        _settings.Save(new AppSettings(CallNoteReminderChannel: CallNoteReminderChannel.DashboardCardOnly));
        _system.CanNotify = false;

        Assert.True(_service.CanNotify);
        await _service.ShowCallNoteRequestAsync(_call, "Anna");

        Assert.Empty(_system.Shown);
        Assert.Single(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public void NotificationOnly_WithoutPermission_CannotNotify()
    {
        _settings.Save(new AppSettings(CallNoteReminderChannel: CallNoteReminderChannel.AndroidNotificationOnly));
        _system.CanNotify = false;

        Assert.False(_service.CanNotify);
    }

    [Fact]
    public async Task Cancel_RemovesTheNotificationAndCompletesTheCard()
    {
        await _service.ShowCallNoteRequestAsync(_call, "Anna");

        _service.Cancel(_call.Id);

        Assert.Contains(_call.Id, _system.Cancelled);
        await WaitUntilAsync(async () => (await _cards.GetVisibleCardsAsync()).Count == 0);
    }

    [Fact]
    public async Task AFailingNotification_StillLeavesTheCard()
    {
        _system.ThrowOnShow = true;

        await _service.ShowCallNoteRequestAsync(_call, "Anna");

        Assert.Single(await _cards.GetVisibleCardsAsync());
    }

    [Fact]
    public void CallNoteCards_NeverGetTheCardNotification()
    {
        Assert.False(CardAlertPolicy.AllowsBackgroundNotification(ProactiveCardType.CallNote));
        Assert.False(CardAlertPolicy.AllowsBackgroundNotification(ProactiveCardType.Demo));
        Assert.True(CardAlertPolicy.AllowsBackgroundNotification(ProactiveCardType.ContactReminder));
    }

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var i = 0; i < 100; i++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(10);
        }

        Assert.Fail("The condition was not met in time.");
    }
}

public sealed class DemoModeTests
{
    [Fact]
    public void TheSettings_KeepTheChannelAndTheDemoMode()
    {
        var settings = new AppSettings(CallNoteReminderChannel: CallNoteReminderChannel.DashboardCardOnly, DemoMode: true);
        var stored = AppSettingsStorage.ToStoredValues(settings);

        var read = AppSettingsStorage.FromStoredValues(key => stored.TryGetValue(key, out var v) ? v : null, NullLogger.Instance);

        Assert.Equal(settings, read);
    }

    [Fact]
    public void Defaults_AreBothChannelsAndNoDemo()
    {
        var settings = AppSettingsStorage.FromStoredValues(_ => null, NullLogger.Instance);

        Assert.Equal(CallNoteReminderChannel.Both, settings.CallNoteReminderChannel);
        Assert.False(settings.DemoMode);
    }

    [Fact]
    public void DemoModeService_FollowsTheSettings()
    {
        var settings = new FakeSettingsService();
        var demo = new DemoModeService(settings, NullLogger<DemoModeService>.Instance);
        var changes = new List<bool>();
        demo.Changed += (_, enabled) => changes.Add(enabled);

        settings.Save(settings.Current with { DemoMode = true });
        settings.Save(settings.Current with { TextScale = TextScale.Large });
        settings.Save(settings.Current with { DemoMode = false });

        Assert.Equal([true, false], changes);
        Assert.False(demo.IsEnabled);
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(29, 0, true)]
    [InlineData(31, 0, false)]
    [InlineData(41, 1, true)]
    [InlineData(400, 10, true)]
    public void HintSchedule_ShowsEachHintForThirtyOfFortySeconds(int seconds, long index, bool visible)
    {
        Assert.Equal(new DemoHintSlot(index, visible), DemoHintSchedule.At(TimeSpan.FromSeconds(seconds)));
    }

    [Fact]
    public void DemoTimings_AreMinutesAndSeconds()
    {
        Assert.InRange(TamagotchiOptions.DemoMode.Window, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(3));
        Assert.InRange(DemoModeTimings.VisitorCycle, TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2));
        Assert.InRange(DemoModeTimings.HintPeriod, TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(45));
    }

    [Fact]
    public async Task Park_IsShortInTheDemoModeOnly()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
        var demo = new FakeDemoModeService { IsEnabled = true };
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), time, NullLogger<CardService>.Instance, demo);
        var card = await cards.PublishAsync(new ProactiveCard { Title = "Hinweis" });

        await cards.ParkAsync(card.Id);
        time.Advance(TimeSpan.FromSeconds(31));

        Assert.Single(await cards.GetVisibleCardsAsync());

        demo.IsEnabled = false;
        await cards.ParkAsync(card.Id);
        time.Advance(TimeSpan.FromSeconds(31));
        Assert.Empty(await cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task Cycler_PublishesDemoHintsAndRetiresThemWhenSwitchedOff()
    {
        var time = new ManualTimeProvider(new DateTimeOffset(2026, 12, 12, 10, 0, 0, TimeSpan.Zero));
        var demo = new FakeDemoModeService { IsEnabled = true };
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), time, NullLogger<CardService>.Instance);
        var real = await cards.PublishAsync(new ProactiveCard { Title = "Echt", SourceKey = "real" });
        using var cycler = new DemoHintCycler(demo, cards, time, NullLogger<DemoHintCycler>.Instance);

        await cycler.TickAsync();
        Assert.Contains(await cards.GetVisibleCardsAsync(), c => c.CardType == ProactiveCardType.Demo);

        time.Advance(TimeSpan.FromSeconds(35));
        await cycler.TickAsync();
        Assert.DoesNotContain(await cards.GetVisibleCardsAsync(), c => c.CardType == ProactiveCardType.Demo);

        time.Advance(TimeSpan.FromSeconds(10));
        await cycler.TickAsync();
        Assert.Contains(await cards.GetVisibleCardsAsync(), c => c.CardType == ProactiveCardType.Demo);

        demo.IsEnabled = false;
        await cycler.TickAsync();
        var visible = await cards.GetVisibleCardsAsync();
        Assert.DoesNotContain(visible, c => c.CardType == ProactiveCardType.Demo);
        Assert.Contains(visible, c => c.Id == real.Id);
    }
}

public sealed class SocialVisitorTests
{
    private const float Clearance = 1;

    private static readonly DateTimeOffset Noon = new(2026, 12, 12, 12, 0, 0, TimeSpan.Zero);

    public static TheoryData<SocialVisitorKind> Kinds => new()
    {
        SocialVisitorKind.Bird, SocialVisitorKind.Hedgehog, SocialVisitorKind.Meerkat, SocialVisitorKind.Fennec
    };

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryFrameInEverySlot_StaysInsideTheCanvas(SocialVisitorKind kind)
    {
        for (var slot = 0; slot < SocialVisitorPolicy.MaxVisitors; slot++)
        {
            for (var seconds = 0.0; seconds < 12; seconds += 0.01)
            {
                var e = SocialVisitorGeometry.GetExtents(kind, slot, SocialVisitorGeometry.Lift(kind, seconds, slot));

                Assert.True(e.MinX >= Clearance, $"{kind} left {e.MinX}");
                Assert.True(e.MinY >= Clearance, $"{kind} top {e.MinY}");
                Assert.True(e.MaxX <= SocialVisitorGeometry.CanvasWidth - Clearance, $"{kind} right {e.MaxX}");
                Assert.True(e.MaxY <= SocialVisitorGeometry.CanvasHeight, $"{kind} bottom {e.MaxY}");
            }
        }
    }

    [Theory]
    [MemberData(nameof(Kinds))]
    public void TwoSlots_NeverOverlap(SocialVisitorKind kind)
    {
        var right = SocialVisitorGeometry.GetExtents(kind, 0, 0);
        var left = SocialVisitorGeometry.GetExtents(kind, 1, 0);

        Assert.True(left.MaxX <= right.MinX);
    }

    [Fact]
    public void AtRest_VisitorsStandOnTheGround()
    {
        Assert.Equal(0, SocialVisitorGeometry.Lift(SocialVisitorKind.Bird, 0, 0));
    }

    [Fact]
    public void Visitors_FollowTheCalls()
    {
        Assert.Empty(SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Sad, calls: 0), TamagotchiScene.Meadow, Noon, false));
        Assert.Single(SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Sad, calls: 1), TamagotchiScene.Meadow, Noon, false));
        Assert.Equal(2, SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Happy, calls: 3), TamagotchiScene.Meadow, Noon, false).Count);
        Assert.Single(SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Happy, calls: 0), TamagotchiScene.Meadow, Noon, false));
        Assert.Empty(SocialVisitorPolicy.Resolve(null, TamagotchiScene.Meadow, Noon, false));
    }

    [Fact]
    public void Visitors_BelongToTheirLandscape()
    {
        var desert = SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Happy, calls: 2), TamagotchiScene.Desert, Noon, false);

        Assert.All(desert, v => Assert.Contains(v, new[] { SocialVisitorKind.Meerkat, SocialVisitorKind.Fennec }));
    }

    [Fact]
    public void DemoMode_CyclesTheVisitorsWithinMinutes()
    {
        var counts = Enumerable.Range(0, 4)
            .Select(i => SocialVisitorPolicy.Resolve(Status(TamagotchiMood.Sad, 0), TamagotchiScene.Meadow, Noon + (DemoModeTimings.VisitorCycle * i), true).Count)
            .ToHashSet();

        Assert.Equal(new HashSet<int> { 0, 1, 2 }, counts);
    }

    private static TamagotchiStatus Status(TamagotchiMood mood, int calls) =>
        new(mood, 0.5, new TamagotchiActivity(calls, 0, 0, 0), [], TimeSpan.FromHours(48));
}

public sealed class EmergencySmsTests : IAsyncLifetime
{
    private readonly TestDatabase _db = new();
    private readonly FakeEmergencyLocationProvider _location = new();
    private readonly FakeEmergencyDialer _dialer = new();
    private readonly FakeEmergencySmsSender _sms = new();
    private readonly EmergencyOptions _options = new() { LocationTimeout = TimeSpan.FromSeconds(3), SmsTimeout = TimeSpan.FromMilliseconds(200) };
    private readonly EmergencyHelpService _service;

    public EmergencySmsTests()
    {
        var dispatcher = new EmergencyAlertDispatcher(
            _db.People, _db.EmergencyAlerts, new FakeEmergencyPushClient(), new FakeConnectivityChecker(), _options,
            new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 14, 0, 0, TimeSpan.Zero)), NullLogger<EmergencyAlertDispatcher>.Instance);
        _service = new EmergencyHelpService(
            _location, dispatcher, _db.EmergencySettings, _dialer, _db.People, _options, NullLogger<EmergencyHelpService>.Instance, _sms);
    }

    public async Task InitializeAsync()
    {
        await _db.People.SavePersonAsync(new Person { Id = Guid.NewGuid(), Name = "Maria", IsPrimaryUser = true });
        await _db.EmergencySettings.SaveAsync(new EmergencySettings { EmergencyPhoneNumber = "+436641234567", IsAutoCallEnabled = true });
    }

    public async Task DisposeAsync() => await _db.DisposeAsync();

    [Fact]
    public void MapsLink_UsesTheInvariantCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-AT");
            Assert.Equal("https://maps.google.com/?q=48.2082,16.3738", EmergencySmsText.CreateMapsLink(FakeEmergencyLocationProvider.Vienna));
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public async Task SendHelp_SendsTheMapLinkAlongsideTheCall()
    {
        var result = await _service.SendHelpAsync();

        var (number, text) = Assert.Single(_sms.Sent);
        Assert.Equal("+436641234567", number);
        Assert.Contains("https://maps.google.com/?q=48.2082,16.3738", text, StringComparison.Ordinal);
        Assert.Contains("Maria", text, StringComparison.Ordinal);
        Assert.True(result.IsCallPlaced);
    }

    [Fact]
    public async Task WithoutPosition_TheMessageGoesOutWithoutLink()
    {
        _location.Location = null;

        await _service.SendHelpAsync();

        Assert.DoesNotContain("maps.google.com", Assert.Single(_sms.Sent).Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, true, false)]
    [InlineData(true, false, true)]
    public async Task AFailingMessage_NeverBlocksTheCall(bool hasPermission, bool throws, bool hangs)
    {
        _sms.HasPermission = hasPermission;
        _sms.Throws = throws;
        _sms.Hangs = hangs;

        var result = await _service.SendHelpAsync();

        Assert.True(result.IsCallPlaced);
        Assert.Single(_dialer.Calls);
    }

    [Fact]
    public async Task WithoutNumber_NoMessageIsSent()
    {
        await _db.EmergencySettings.SaveAsync(new EmergencySettings());

        await _service.SendHelpAsync();

        Assert.Empty(_sms.Sent);
    }
}
