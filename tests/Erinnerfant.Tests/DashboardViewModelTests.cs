using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Places;
using Erinnerfant.Services.Weather;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>The start page sections of issue #29: header, appearance, stacked hints, contacts and places.</summary>
public sealed class DashboardViewModelTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 17, 4, 30, TimeSpan.Zero);

    private readonly ManualTimeProvider _time = new(Now);
    private readonly WidgetActionMenuViewModel _menus = new();
    private readonly FakePhoneCallLauncher _phone = new();
    private readonly FakeNavigation _navigation = new();
    private readonly FakeFeatureFlagService _features = new();

    [Fact]
    public void Header_ShowsTheTimeAndTicksEveryMinute()
    {
        var header = CreateHeader();
        header.Start();
        var first = header.TimeText;

        _time.Advance(TimeSpan.FromSeconds(30));

        Assert.Equal(Now.ToLocalTime().ToString("HH:mm"), first);
        Assert.Equal(Now.AddSeconds(30).ToLocalTime().ToString("HH:mm"), header.TimeText);
        Assert.NotEqual(first, header.TimeText);
    }

    [Fact]
    public void Header_StopsTickingWhenThePageIsLeft()
    {
        var header = CreateHeader();
        header.Start();
        header.Stop();
        var stopped = header.TimeText;

        _time.Advance(TimeSpan.FromMinutes(5));

        Assert.Equal(stopped, header.TimeText);
    }

    [Fact]
    public void Header_ShowsTheDateOnlyInTheNoticeBarAndNotWhenScrolled()
    {
        var header = CreateHeader();
        var modes = new List<DashboardHeaderMode>();
        header.ModeChanged += (_, mode) => modes.Add(mode);

        Assert.True(header.IsExpanded);

        header.UpdateNotices(true);
        Assert.True(header.IsCompact);
        Assert.True(header.ShowsCompactDate);

        header.UpdateScroll(300);
        Assert.True(header.IsCompact);
        Assert.False(header.ShowsCompactDate);

        Assert.Equal([DashboardHeaderMode.NoticeBar, DashboardHeaderMode.Collapsed], modes);
    }

    [Fact]
    public async Task Header_ShowsTheWeatherWhenKnown()
    {
        var header = CreateHeader(new WeatherSnapshot(-0.4, WeatherCondition.Snow, true, Now));

        await header.RefreshWeatherAsync();

        Assert.True(header.HasWeather);
        Assert.Equal(Icons.WeatherSnow, header.WeatherGlyph);
        Assert.Equal("0°", header.TemperatureText);
        Assert.Equal("Schnee", header.WeatherText);
        Assert.Contains("Schnee", header.AccessibleText);
    }

    [Fact]
    public async Task Header_PlacesTheKnownWeatherBesideTheClockOrOnTheRight()
    {
        var header = CreateHeader(new WeatherSnapshot(3, WeatherCondition.Clear, true, Now));
        header.IsWeatherBesideClock = true;
        Assert.False(header.ShowWeatherBesideClock);

        await header.RefreshWeatherAsync();

        Assert.True(header.ShowWeatherBesideClock);
        Assert.False(header.ShowWeatherAtRight);

        header.IsWeatherBesideClock = false;

        Assert.False(header.ShowWeatherBesideClock);
        Assert.True(header.ShowWeatherAtRight);
    }

    [Fact]
    public async Task Header_LeavesTheWeatherOutWhenItFails()
    {
        var header = CreateHeader(failWeather: true);

        await header.RefreshWeatherAsync();

        Assert.False(header.HasWeather);
        Assert.False(header.HasError);
    }

    [Fact]
    public void ClearNight_ShowsAMoon()
    {
        Assert.Equal(Icons.WeatherClearNight, WeatherPresentation.GetGlyph(new WeatherSnapshot(5, WeatherCondition.Clear, false, Now)));
        Assert.Equal("Klar", WeatherPresentation.GetText(new WeatherSnapshot(5, WeatherCondition.Clear, false, Now)));
    }

    [Fact]
    public void Appearance_FollowsSettingsChangesLiveWhileActive()
    {
        var settings = new FakeSettingsService();
        var appearance = new DashboardAppearanceViewModel(settings, new FakeSystemAccessibilityService(), new InlineUiDispatcher());
        appearance.Activate();

        settings.Save(settings.Current with { HelpButtonStyle = HelpButtonStyle.Compact, SimpleView = true, Contrast = ContrastMode.Normal });

        Assert.True(appearance.IsHelpCompact);
        Assert.False(appearance.IsHelpProminent);
        Assert.True(appearance.IsHelpShown);
        Assert.False(appearance.ShowDecorations);
        Assert.True(appearance.ShowFlatBackground);
    }

    [Theory]
    [InlineData(HelpButtonStyle.Prominent, true, false, true)]
    [InlineData(HelpButtonStyle.Compact, false, true, true)]
    [InlineData(HelpButtonStyle.Hidden, false, false, false)]
    public void Appearance_ShowsExactlyTheButtonOfTheChosenHelpStyle(HelpButtonStyle style, bool prominent, bool compact, bool shown)
    {
        var settings = new FakeSettingsService();
        settings.Save(new AppSettings(HelpButtonStyle: style));
        var appearance = new DashboardAppearanceViewModel(settings, new FakeSystemAccessibilityService(), new InlineUiDispatcher());

        Assert.Equal(prominent, appearance.IsHelpProminent);
        Assert.Equal(compact, appearance.IsHelpCompact);
        Assert.Equal(shown, appearance.IsHelpShown);
    }

    [Fact]
    public void Appearance_RaisesTheVisibilityOfBothHelpButtonsWhenTheStyleChanges()
    {
        var settings = new FakeSettingsService();
        var appearance = new DashboardAppearanceViewModel(settings, new FakeSystemAccessibilityService(), new InlineUiDispatcher());
        appearance.Activate();
        var raised = new List<string?>();
        appearance.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        settings.Save(settings.Current with { HelpButtonStyle = HelpButtonStyle.Compact });

        Assert.Contains(nameof(DashboardAppearanceViewModel.IsHelpProminent), raised);
        Assert.Contains(nameof(DashboardAppearanceViewModel.IsHelpCompact), raised);
    }

    [Fact]
    public void Appearance_ReadsChangesMadeWhileInactiveWhenActivatedAgain()
    {
        var settings = new FakeSettingsService();
        var appearance = new DashboardAppearanceViewModel(settings, new FakeSystemAccessibilityService(), new InlineUiDispatcher());
        appearance.Activate();
        appearance.Deactivate();

        settings.Save(settings.Current with { HelpButtonStyle = HelpButtonStyle.Hidden });
        Assert.True(appearance.IsHelpShown);

        appearance.Activate();
        Assert.False(appearance.IsHelpShown);
    }

    [Fact]
    public void Appearance_HighContrastHidesDecorations()
    {
        var accessibility = new FakeSystemAccessibilityService { Current = new SystemAccessibilityState(IsHighContrastEnabled: true) };

        var appearance = new DashboardAppearanceViewModel(new FakeSettingsService(), accessibility, new InlineUiDispatcher());

        Assert.False(appearance.ShowDecorations);
    }

    [Fact]
    public async Task HeadsUp_StacksTheNewestThreeWithTheirOwnArrivalTime()
    {
        var (stack, cards) = CreateStack();
        for (var i = 1; i <= 5; i++)
        {
            await Publish(cards, $"Hinweis {i}");
            _time.Advance(TimeSpan.FromMinutes(1));
        }

        await stack.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Hinweis 5", "Hinweis 4", "Hinweis 3"], stack.Notices.Select(n => n.Card.Title));
        Assert.Equal(2, stack.HiddenCount);
        Assert.Equal("2 weitere Hinweise im Tagebuch", stack.MoreText);
        Assert.All(stack.Notices, n => Assert.StartsWith("Eingegangen ", n.ArrivalText));
        Assert.NotEqual(stack.Notices[0].ArrivalText, stack.Notices[2].ArrivalText);
    }

    [Fact]
    public async Task HeadsUp_ReportsWhenHintsAppearSoTheHeaderShowsTheNoticeBar()
    {
        var (stack, cards) = CreateStack();
        var header = CreateHeader();
        stack.HasNoticesChanged += (_, has) => header.UpdateNotices(has);
        stack.Activate();
        await stack.LoadCommand.ExecuteAsync(null);

        var card = await Publish(cards, "Anna anrufen");
        Assert.True(stack.HasNotices);
        Assert.Equal(DashboardHeaderMode.NoticeBar, header.Mode);

        await cards.DismissAsync(card.Id);
        Assert.False(stack.HasNotices);
        Assert.Equal(DashboardHeaderMode.Expanded, header.Mode);
    }

    [Fact]
    public async Task HeadsUp_TapCallsAndCompletesTheReminder()
    {
        var (stack, cards) = CreateStack();
        await Publish(cards, "Anna anrufen", ProactiveCardAction.Call, "+43 1 234");
        await stack.LoadCommand.ExecuteAsync(null);

        await stack.Notices[0].Card.RunPrimaryCommand.ExecuteAsync(null);

        Assert.Equal(["+43 1 234"], _phone.Called);
        Assert.Empty(await cards.GetVisibleCardsAsync());
    }

    [Fact]
    public async Task HeadsUp_MenuOffersTheCardsSecondaryActionsBeneathIt()
    {
        var (stack, cards) = CreateStack();
        await Publish(cards, "Termin", detail: "Morgen 9 Uhr beim Hausarzt");
        await stack.LoadCommand.ExecuteAsync(null);
        var notice = stack.Notices[0];

        await notice.Card.ShowActionsCommand.ExecuteAsync(null);

        Assert.True(notice.IsMenuOpen);
        Assert.Equal(["Mehr dazu", "Später erinnern", "Ausblenden"], notice.MenuActions.Select(a => a.Title));

        notice.MenuActions[0].Command.Execute(null);
        Assert.True(notice.IsDetailVisible);
        Assert.False(notice.IsMenuOpen);
    }

    [Fact]
    public async Task HeadsUp_HidingACardRemovesIt()
    {
        var (stack, cards) = CreateStack();
        stack.Activate();
        await Publish(cards, "Termin");
        await stack.LoadCommand.ExecuteAsync(null);

        var hide = stack.Notices[0].MenuActions.Single(a => a.Title == "Ausblenden");
        hide.Command.Execute(null);
        await Task.Yield();

        Assert.False(stack.HasNotices);
    }

    [Fact]
    public void Contacts_HeartsAndStarsComeFirstThenTheMostRecentlyCalled()
    {
        var contacts = new[]
        {
            Contact("Zoe", lastCalled: Now.UtcDateTime.AddDays(-1)),
            Contact("Anna", ContactImportance.Star),
            Contact("Ben", ContactImportance.Heart),
            Contact("Carl", lastCalled: Now.UtcDateTime.AddDays(-10)),
            Contact("Old", isActive: false)
        };

        var ordered = DashboardContactsViewModel.Select(contacts).Select(c => c.DisplayName);

        Assert.Equal(["Ben", "Anna", "Zoe", "Carl"], ordered);
    }

    [Fact]
    public async Task Contacts_ShowRoundAvatarsWithInitialsAndGroupAndCallOnTap()
    {
        var contact = Contact("Anna Huber", ContactImportance.Heart, group: ContactGroup.Family);
        var service = new StubContactService([contact], "+43 660 1234");
        var section = CreateContacts(service);

        await section.LoadCommand.ExecuteAsync(null);
        var avatar = Assert.Single(section.Contacts);
        await avatar.CallCommand.ExecuteAsync(null);

        Assert.True(section.IsAvailable);
        Assert.Equal("AH", avatar.Initials);
        Assert.Equal("Familie", avatar.RoleText);
        Assert.False(avatar.HasPhoto);
        Assert.Equal(["+43 660 1234"], _phone.Called);
        Assert.Equal(["Anrufen", "Letzte Anrufe"], avatar.MenuActions.Select(a => a.Title));
    }

    [Fact]
    public async Task Contacts_WithoutNumber_ExplainCalmly()
    {
        var section = CreateContacts(new StubContactService([Contact("Anna")], number: null));
        await section.LoadCommand.ExecuteAsync(null);

        await section.Contacts[0].CallCommand.ExecuteAsync(null);

        Assert.Empty(_phone.Called);
        Assert.Equal("Für diesen Kontakt ist keine Telefonnummer gespeichert.", section.ErrorMessage);
    }

    [Fact]
    public async Task Contacts_StayHiddenWhileTheFeatureIsOff()
    {
        _features.Disabled.Add(FeatureNames.Contacts);
        var section = CreateContacts(new StubContactService([Contact("Anna")], "1"));

        await section.LoadCommand.ExecuteAsync(null);

        Assert.False(section.IsAvailable);
        Assert.Empty(section.Contacts);
    }

    [Fact]
    public void Places_HomeComesFirstAndPlacesWithoutPositionOrVehiclesAreLeftOut()
    {
        var places = new[]
        {
            Place("Apotheke", PlaceIcon.Pharmacy, visits: 10),
            Place("Daheim", PlaceIcon.Home, visits: 1),
            Place("Schule", PlaceIcon.School, visits: 3),
            Place("Auto", PlaceIcon.Car, visits: 50),
            Place("Irgendwo", PlaceIcon.None, visits: 99, withPosition: false)
        };

        Assert.Equal(["Daheim", "Apotheke", "Schule"], DashboardPlacesViewModel.Select(places).Select(p => p.Name));
    }

    [Fact]
    public async Task Places_ShowAFittingPictureAndOpenTheMap()
    {
        var maps = new StubMapLauncher();
        var section = CreatePlaces([Place("Apotheke", PlaceIcon.Pharmacy)], maps);

        await section.LoadCommand.ExecuteAsync(null);
        var tile = Assert.Single(section.Places);
        await tile.OpenCommand.ExecuteAsync(null);
        tile.MenuActions.Single(a => a.Title == "Weg dorthin").Command.Execute(null);
        await Task.Yield();

        Assert.Equal(PlaceTileArt.Pharmacy, tile.Art);
        Assert.Equal(["show:Apotheke", "route:Apotheke"], maps.Opened);
    }

    [Fact]
    public async Task Places_ReportAMissingMapApp()
    {
        var section = CreatePlaces([Place("Daheim", PlaceIcon.Home)], new StubMapLauncher { Result = false });
        await section.LoadCommand.ExecuteAsync(null);

        await section.Places[0].OpenCommand.ExecuteAsync(null);

        Assert.Equal("Die Karte konnte nicht geöffnet werden.", section.ErrorMessage);
    }

    private static SocialContact Contact(
        string name,
        ContactImportance importance = ContactImportance.Unmarked,
        DateTime? lastCalled = null,
        bool isActive = true,
        ContactGroup? group = null) =>
        new() { Id = Guid.NewGuid(), DisplayName = name, Importance = importance, LastCalledAtUtc = lastCalled, IsActive = isActive, Group = group };

    private static Place Place(string name, PlaceIcon icon, int visits = 0, bool withPosition = true) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Icon = icon,
            VisitCount = visits,
            Latitude = withPosition ? 48.2 : null,
            Longitude = withPosition ? 16.4 : null
        };

    private static Task<ProactiveCard> Publish(
        CardService cards,
        string title,
        ProactiveCardAction action = ProactiveCardAction.None,
        string? payload = null,
        string? detail = null) =>
        cards.PublishAsync(new ProactiveCard
        {
            CardType = ProactiveCardType.General,
            Title = title,
            ShortText = $"Text zu {title}",
            DetailText = detail,
            PrimaryAction = action,
            PrimaryActionPayload = payload,
            SecondaryActions = ProactiveCardSecondaryActions.Info | ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss
        });

    private DashboardHeaderViewModel CreateHeader(WeatherSnapshot? weather = null, bool failWeather = false) =>
        new(_time, new StubWeatherService(weather, failWeather), new InlineUiDispatcher(), NullLogger<DashboardHeaderViewModel>.Instance);

    private (HeadsUpStackViewModel Stack, CardService Cards) CreateStack()
    {
        var cards = new CardService(new InMemoryCardRepository(), new FakeCardAlertCoordinator(), _time, NullLogger<CardService>.Instance);
        var stack = new HeadsUpStackViewModel(cards, _phone, _navigation, new InlineUiDispatcher(), _time, _menus, NullLogger<HeadsUpStackViewModel>.Instance);
        return (stack, cards);
    }

    private DashboardContactsViewModel CreateContacts(IContactService contacts) =>
        new(contacts, new PassThroughContactCache(contacts), _features, _phone, _navigation, _menus, new FakeDashboardWidgetSettingsService(), _time, new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardContactsViewModel>.Instance);

    private DashboardPlacesViewModel CreatePlaces(IReadOnlyList<Place> places, IMapLauncher maps) =>
        new(new StubPlaceService(places), _features, maps, _menus, new FakeDashboardWidgetSettingsService(), new FakeSettingsService(), new InlineUiDispatcher(), NullLogger<DashboardPlacesViewModel>.Instance);

    private sealed class StubWeatherService(WeatherSnapshot? weather, bool fail) : IWeatherService
    {
        public Task<WeatherSnapshot?> GetCurrentAsync(CancellationToken cancellationToken = default) =>
            fail ? throw new HttpRequestException("offline") : Task.FromResult(weather);
    }

    internal sealed class StubContactService(IReadOnlyList<SocialContact> contacts, string? number) : IContactService
    {
        public Task<IReadOnlyList<SocialContact>> GetContactsAsync() => Task.FromResult(contacts);

        public Task<IReadOnlyList<ContactPhoneNumber>> GetAllPhoneNumbersAsync() => Task.FromResult<IReadOnlyList<ContactPhoneNumber>>(number is null ? [] : contacts.Select(c => new ContactPhoneNumber { ContactId = c.Id, Number = number }).ToList());

        public Task<SocialContactDetails?> GetContactAsync(Guid id)
        {
            var contact = contacts.FirstOrDefault(c => c.Id == id);
            IReadOnlyList<ContactPhoneNumber> numbers = number is null ? [] : [new ContactPhoneNumber { ContactId = id, Number = number }];
            return Task.FromResult(contact is null ? null : new SocialContactDetails(contact, numbers));
        }

        public Task SetGroupAsync(Guid id, ContactGroup? group) => throw new NotSupportedException();

        public Task SetImportanceAsync(Guid id, ContactImportance importance) => throw new NotSupportedException();

        public Task DeleteContactAsync(Guid id) => throw new NotSupportedException();
    }

    internal sealed class StubPlaceService(IReadOnlyList<Place> places) : IPlaceService
    {
        public Task<IReadOnlyList<Place>> GetPlacesAsync() => Task.FromResult(places);

        public Task<IReadOnlyList<Place>> GetSuggestionsAsync() => throw new NotSupportedException();

        public Task<Place?> GetPlaceAsync(Guid id) => throw new NotSupportedException();

        public Task<IReadOnlyList<Place>> GetVehiclesAsync() => throw new NotSupportedException();

        public Task<Place> SaveManualPlaceAsync(ManualPlaceInput input) => throw new NotSupportedException();

        public Task<Place> RenamePlaceAsync(Guid id, string name) => throw new NotSupportedException();

        public Task<Place> KeepSuggestionAsync(Guid id, string? newName = null) => throw new NotSupportedException();

        public Task DeletePlaceAsync(Guid id) => throw new NotSupportedException();

        public Task<Place> SaveVehicleAsync(Guid? id, string name, BluetoothDeviceInfo? device) => throw new NotSupportedException();
    }

    internal sealed class StubMapLauncher : IMapLauncher
    {
        public List<string> Opened { get; } = new();

        public bool Result { get; set; } = true;

        public Task<bool> ShowAsync(GeoCoordinate position, string name)
        {
            Opened.Add($"show:{name}");
            return Task.FromResult(Result);
        }

        public Task<bool> NavigateAsync(GeoCoordinate position, string name)
        {
            Opened.Add($"route:{name}");
            return Task.FromResult(Result);
        }
    }
}
