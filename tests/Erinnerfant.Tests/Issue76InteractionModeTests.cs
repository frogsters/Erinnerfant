using System.Xml.Linq;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;
using Erinnerfant.Services.Settings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// The three interaction modes of the start page tiles (issue #76): persistence, migration from the simple view, the
/// separation from the simple view and the text size, the three-dot button, the long press as a tap and the hints.
/// </summary>
public sealed class Issue76InteractionModeTests : IDisposable
{
    private readonly ManualTimeProvider _time = new(new DateTimeOffset(2026, 12, 13, 18, 0, 0, TimeSpan.Zero));
    private readonly WidgetInteractionState _state;

    public Issue76InteractionModeTests() => _state = new WidgetInteractionState(_time) { HasSecondaryActions = true };

    public void Dispose() => _state.Dispose();

    private static AppSettings Load(Dictionary<string, string> stored) =>
        AppSettingsStorage.FromStoredValues(key => stored.GetValueOrDefault(key), NullLogger.Instance);

    private static string Text(string file) => File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath(file));

    private static XDocument Markup(string file) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath(file));

    // Setting and persistence

    [Fact]
    public void DefaultMode_IsBoth_SoNothingChangesForExistingUsers()
    {
        Assert.Equal(InteractionMode.Both, new AppSettings().InteractionMode);
        Assert.Equal(InteractionMode.Both, Load([]).InteractionMode);
    }

    [Theory]
    [InlineData(InteractionMode.LongPressOnly, "LongPressOnly")]
    [InlineData(InteractionMode.Both, "Both")]
    [InlineData(InteractionMode.ButtonOnly, "ButtonOnly")]
    public void Mode_IsStoredByNameUnderItsOwnKeyAndReadBack(InteractionMode mode, string name)
    {
        var stored = AppSettingsStorage.ToStoredValues(new AppSettings(InteractionMode: mode));

        Assert.Equal(name, stored["settings.interactionMode"]);
        Assert.Equal(mode, Load(stored.ToDictionary(p => p.Key, p => p.Value)).InteractionMode);
    }

    [Fact]
    public void StoredMode_WinsOverTheSimpleView()
    {
        var settings = Load(new() { ["settings.simpleView"] = "true", ["settings.interactionMode"] = "ButtonOnly" });

        Assert.True(settings.SimpleView);
        Assert.Equal(InteractionMode.ButtonOnly, settings.InteractionMode);
    }

    [Theory]
    [InlineData("false", InteractionMode.Both)]
    [InlineData("true", InteractionMode.LongPressOnly)]
    public void WithoutAStoredMode_TheSimpleViewMigratesToTheModeItImplied(string simpleView, InteractionMode expected)
    {
        var settings = Load(new() { ["settings.simpleView"] = simpleView });

        Assert.Equal(expected, settings.InteractionMode);
        Assert.Equal(expected, InteractionModePolicy.MigrateFromSimpleView(simpleView == "true"));
    }

    [Fact]
    public void InvalidStoredMode_FallsBackToTheMigratedValue()
    {
        var settings = Load(new() { ["settings.simpleView"] = "true", ["settings.interactionMode"] = "Loud" });

        Assert.Equal(InteractionMode.LongPressOnly, settings.InteractionMode);
    }

    [Fact]
    public void Mode_IsIndependentOfTheSimpleViewAndTheTextSize()
    {
        var appearance = DashboardAppearance.Resolve(
            new AppSettings(SimpleView: true, TextScale: TextScale.ExtraLarge, InteractionMode: InteractionMode.Both),
            SystemAccessibilityState.Default);

        Assert.Equal(InteractionMode.Both, appearance.InteractionMode);
        Assert.True(appearance.ShowMoreButtons);
        Assert.False(appearance.ShowDecorations);
    }

    // The rules of the three modes

    [Theory]
    [InlineData(InteractionMode.LongPressOnly, false, true, false)]
    [InlineData(InteractionMode.Both, true, true, false)]
    [InlineData(InteractionMode.ButtonOnly, true, false, true)]
    public void Policy_DecidesTheButtonTheLongPressAndTheContactLayout(InteractionMode mode, bool button, bool longPressMenu, bool apart)
    {
        Assert.Equal(button, InteractionModePolicy.ShowsMoreButton(mode));
        Assert.Equal(longPressMenu, InteractionModePolicy.OpensMenuOnLongPress(mode));
        Assert.Equal(apart, InteractionModePolicy.SeparatesMoreButton(mode));
    }

    [Theory]
    [InlineData(InteractionMode.LongPressOnly, false, false, false)]
    [InlineData(InteractionMode.LongPressOnly, true, false, false)]
    [InlineData(InteractionMode.LongPressOnly, false, true, false)]
    [InlineData(InteractionMode.Both, false, false, true)]
    [InlineData(InteractionMode.Both, true, false, false)]
    [InlineData(InteractionMode.Both, false, true, true)]
    [InlineData(InteractionMode.ButtonOnly, false, false, true)]
    [InlineData(InteractionMode.ButtonOnly, true, false, true)]
    [InlineData(InteractionMode.ButtonOnly, false, true, false)]
    public void Policy_ShowsASingleButtonInEveryModeWithButtonsAndSwapsOnlyTwins(InteractionMode mode, bool isSeparate, bool hasSeparateTwin, bool shown)
    {
        Assert.Equal(shown, InteractionModePolicy.ShowsMoreButton(mode, isSeparate, hasSeparateTwin));
    }

    [Theory]
    [InlineData(InteractionMode.LongPressOnly, false)]
    [InlineData(InteractionMode.Both, true)]
    [InlineData(InteractionMode.ButtonOnly, true)]
    public void CardButton_IsShownOnlyWithActionsAndAModeThatShowsIt(InteractionMode mode, bool shown)
    {
        _state.Mode = mode;
        Assert.Equal(shown, _state.IsOverlayButtonVisible);

        _state.HasSecondaryActions = false;
        Assert.False(_state.IsOverlayButtonVisible);
    }

    [Theory]
    [InlineData(InteractionMode.LongPressOnly, "secondary")]
    [InlineData(InteractionMode.Both, "secondary")]
    [InlineData(InteractionMode.ButtonOnly, "primary")]
    public void LongPress_OpensTheMenuExceptInTheButtonOnlyModeWhereItIsATap(InteractionMode mode, string expected)
    {
        _state.Mode = mode;
        string? target = null;
        _state.LongPressed += (_, _) => target = _state.LongPressTarget("primary", "secondary");

        _state.Press(5, 5);
        _time.Advance(WidgetInteractionState.DefaultLongPressDuration);

        Assert.Equal(expected, target);
    }

    [Fact]
    public void LongPressAsATap_RunsTheActionOnceTheTapThatEndsItIsSwallowed()
    {
        _state.Mode = InteractionMode.ButtonOnly;
        var longPresses = 0;
        _state.LongPressed += (_, _) => longPresses++;

        _state.Press(5, 5);
        _time.Advance(WidgetInteractionState.DefaultLongPressDuration);
        _state.Release();

        Assert.Equal(1, longPresses);
        Assert.False(_state.TryTakeTap());
    }

    [Fact]
    public void ShortTap_StaysATapInEveryMode()
    {
        foreach (var mode in Enum.GetValues<InteractionMode>())
        {
            _state.Mode = mode;
            _state.Press(5, 5);
            _state.Release();

            Assert.True(_state.TryTakeTap());
        }
    }

    // Screen reader hints

    [Fact]
    public void Hints_MentionTheLongPressOnlyWhereItOpensTheMenu()
    {
        Assert.Contains("Lange drücken", InteractionHints.Contact(InteractionMode.LongPressOnly), StringComparison.Ordinal);
        Assert.Contains("Lange drücken", InteractionHints.Contact(InteractionMode.Both), StringComparison.Ordinal);
        Assert.Contains("drei Punkten", InteractionHints.Contact(InteractionMode.Both), StringComparison.Ordinal);
        Assert.DoesNotContain("Lange drücken", InteractionHints.Contact(InteractionMode.ButtonOnly), StringComparison.Ordinal);
        Assert.Contains("drei Punkten", InteractionHints.Contact(InteractionMode.ButtonOnly), StringComparison.Ordinal);

        Assert.Contains("Lange drücken", InteractionHints.Place(InteractionMode.LongPressOnly), StringComparison.Ordinal);
        Assert.DoesNotContain("Lange drücken", InteractionHints.Place(InteractionMode.ButtonOnly), StringComparison.Ordinal);
        Assert.NotEqual(InteractionHints.Place(InteractionMode.Both), InteractionHints.Place(InteractionMode.ButtonOnly));
    }

    // Admin setting

    [Fact]
    public void AdminChoice_OffersTheThreeLevelsWithBothSelectedAndSavesTheChosenOne()
    {
        var settings = new FakeSettingsService();
        var viewModel = new AppearanceSettingsViewModel(
            settings, new FakeDynamicColorProvider(), new FakeSystemAccessibilityService(), NullLogger<AppearanceSettingsViewModel>.Instance);
        var group = viewModel.Groups.Single(g => g.Title == AppResources.SettingsInteractionModeTitle);

        Assert.Equal([InteractionMode.LongPressOnly, InteractionMode.Both, InteractionMode.ButtonOnly], group.Options.Select(o => (InteractionMode)o.Value));
        Assert.Equal(InteractionMode.Both, (InteractionMode)group.Options.Single(o => o.IsSelected).Value);
        Assert.True(group.HasHint);

        group.Options[2].SelectCommand.Execute(null);

        Assert.Equal(InteractionMode.ButtonOnly, settings.Current.InteractionMode);
        Assert.False(settings.Current.SimpleView);
        Assert.Equal(TextScale.Normal, settings.Current.TextScale);
    }

    [Fact]
    public void AdminChoice_SitsBeneathTheSimpleViewButIsAChoiceOfItsOwn()
    {
        var settings = new FakeSettingsService();
        var viewModel = new AppearanceSettingsViewModel(
            settings, new FakeDynamicColorProvider(), new FakeSystemAccessibilityService(), NullLogger<AppearanceSettingsViewModel>.Instance);
        var titles = viewModel.Groups.Select(g => g.Title).ToList();

        Assert.Equal(titles.IndexOf(AppResources.SettingsSimpleViewTitle) + 1, titles.IndexOf(AppResources.SettingsInteractionModeTitle));
    }

    // Markup: one central mechanism instead of logic per tile

    [Fact]
    public void MainPage_PublishesTheModeAndTheHintsAsResourcesAndUsesThemInTheTemplates()
    {
        var code = Text("CodeBehind/Views/MainPage.xaml.cs");
        var keys = Text("CodeBehind/Controls/DashboardResourceKeys.cs");
        var page = Text("Views/MainPage.xaml");

        Assert.Contains("InteractionHints.Contact(mode)", code, StringComparison.Ordinal);
        Assert.Contains("InteractionHints.Place(mode)", code, StringComparison.Ordinal);
        Assert.Contains("\"DashboardContactHintText\"", keys, StringComparison.Ordinal);
        Assert.Contains("{DynamicResource DashboardContactHintText}", page, StringComparison.Ordinal);
        Assert.Contains("{DynamicResource DashboardPlaceHintText}", page, StringComparison.Ordinal);
        Assert.DoesNotContain("AppResources.DashboardContactHint}", page, StringComparison.Ordinal);
        Assert.DoesNotContain("AppResources.DashboardPlaceHint}", page, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("CodeBehind/Controls/PressBehavior.cs")]
    [InlineData("CodeBehind/Controls/InteractiveWidgetCard.xaml.cs")]
    [InlineData("CodeBehind/Controls/MoreActionsButton.xaml.cs")]
    public void TheSharedControls_ReadTheModeFromTheOneResource(string file)
    {
        Assert.Contains("DashboardResourceKeys.InteractionMode", Text(file), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("CodeBehind/Controls/PressBehavior.cs")]
    [InlineData("CodeBehind/Controls/InteractiveWidgetCard.xaml.cs")]
    public void EveryTileWithAMenu_OffersItAsAnAccessibilityActionInAllModes(string file)
    {
        var code = Text(file);

        Assert.Contains("new AccessibilityActionBinding(", code, StringComparison.Ordinal);
        Assert.Contains("AppResources.WidgetOpenActionsAction", code, StringComparison.Ordinal);
    }

    [Fact]
    public void ContactGridTile_HasASeparateFullSizeButtonBeneathTheNameForTheButtonOnlyMode()
    {
        var buttons = Markup("Controls/ContactWidgetTile.xaml").Descendants().Where(e => e.Name.LocalName == "MoreActionsButton").ToList();

        var onPicture = Assert.Single(buttons, b => (string?)b.Attribute("IsSeparate") is null);
        Assert.Equal("True", (string?)onPicture.Attribute("HasSeparateTwin"));
        var apart = Assert.Single(buttons, b => (string?)b.Attribute("IsSeparate") == "True");
        Assert.NotNull(onPicture.Ancestors().FirstOrDefault(a => (string?)a.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "AvatarArea"));
        Assert.Null(apart.Ancestors().FirstOrDefault(a => (string?)a.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2009/xaml")) == "AvatarArea"));
        Assert.Equal("{Binding ToggleMenuCommand}", (string?)apart.Attribute("Command"));
    }

    [Fact]
    public void TheThreeDotButtonNoLongerFollowsTheSimpleViewResource()
    {
        Assert.DoesNotContain("DashboardShowMoreButtons", Text("Controls/MoreActionsButton.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("DashboardShowMoreButtons", Text("CodeBehind/Views/MainPage.xaml.cs"), StringComparison.Ordinal);
    }
}
