using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class AppearanceSettingsViewModelTests
{
    [Fact]
    public void TamagotchiChoices_ShowTheElephantOnTheMeadowAndAllowTheGrumpyMoodByDefault()
    {
        var viewModel = CreateViewModel();

        Assert.True((bool)Selected(viewModel, AppResources.SettingsTamagotchiTitle));
        Assert.Equal(TamagotchiScene.Meadow, (TamagotchiScene)Selected(viewModel, AppResources.SettingsTamagotchiSceneTitle));
        Assert.True((bool)Selected(viewModel, AppResources.SettingsTamagotchiGrumpyTitle));
        Assert.Equal(["Wiese", "Wüste"], viewModel.Groups.Single(g => g.Title == AppResources.SettingsTamagotchiSceneTitle).Options.Select(o => o.Title));
    }

    [Fact]
    public void TamagotchiChoices_AreSavedWhenChosen()
    {
        var viewModel = CreateViewModel();

        Choose(viewModel, AppResources.SettingsTamagotchiSceneTitle, TamagotchiScene.Desert);
        Choose(viewModel, AppResources.SettingsTamagotchiGrumpyTitle, false);
        Choose(viewModel, AppResources.SettingsTamagotchiTitle, false);

        Assert.Equal(TamagotchiScene.Desert, _settings.Current.TamagotchiScene);
        Assert.False(_settings.Current.TamagotchiAllowGrumpyMood);
        Assert.False(_settings.Current.ShowTamagotchi);
    }

    private static object Selected(AppearanceSettingsViewModel viewModel, string title) =>
        viewModel.Groups.Single(g => g.Title == title).Options.Single(o => o.IsSelected).Value;

    private static void Choose(AppearanceSettingsViewModel viewModel, string title, object value) =>
        viewModel.Groups.Single(g => g.Title == title).Options.Single(o => o.Value.Equals(value)).SelectCommand.Execute(null);

    private readonly FakeSettingsService _settings = new();

    [Fact]
    public void TextSizeChoice_OffersFiveTiersFromExtraSmallToExtraLarge()
    {
        var group = TextSizeGroup(CreateViewModel());

        Assert.Equal(
            [TextScale.ExtraSmall, TextScale.Small, TextScale.Normal, TextScale.Large, TextScale.ExtraLarge],
            group.Options.Select(o => (TextScale)o.Value));
        Assert.Equal(["Sehr klein", "Klein", "Normal", "Groß", "Sehr groß"], group.Options.Select(o => o.Title));
    }

    [Fact]
    public void ChoosingExtraSmall_SavesItAsTheAppWideTextSize()
    {
        var group = TextSizeGroup(CreateViewModel());

        group.Options[0].SelectCommand.Execute(null);

        Assert.Equal(TextScale.ExtraSmall, _settings.Current.TextScale);
        Assert.True(group.Options[0].IsSelected);
    }

    [Fact]
    public void StoredExtraSmall_IsShownAsSelected()
    {
        _settings.Save(new AppSettings(TextScale: TextScale.ExtraSmall));

        var group = TextSizeGroup(CreateViewModel());

        Assert.Equal(TextScale.ExtraSmall, (TextScale)group.Options.Single(o => o.IsSelected).Value);
    }

    [Fact]
    public void CardToneChoice_IsOnByDefaultAndMutesWhenChosen()
    {
        var group = CreateViewModel().Groups.Single(g => g.Title == AppResources.SettingsCardToneTitle);

        Assert.Equal([false, true], group.Options.Select(o => (bool)o.Value));
        Assert.False((bool)group.Options.Single(o => o.IsSelected).Value);

        group.Options[1].SelectCommand.Execute(null);

        Assert.True(_settings.Current.MuteCardTones);
        Assert.Equal(TextScale.Normal, _settings.Current.TextScale);
    }

    [Fact]
    public void SimpleViewChoice_IsOffByDefaultAndSavesWhenChosen()
    {
        var group = CreateViewModel().Groups.Single(g => g.Title == AppResources.SettingsSimpleViewTitle);

        Assert.Equal([false, true], group.Options.Select(o => (bool)o.Value));
        Assert.False((bool)group.Options.Single(o => o.IsSelected).Value);
        Assert.True(group.HasHint);

        group.Options[1].SelectCommand.Execute(null);

        Assert.True(_settings.Current.SimpleView);
    }

    [Fact]
    public void HelpButtonChoice_OffersProminentCompactAndHidden()
    {
        var group = CreateViewModel().Groups.Single(g => g.Title == AppResources.SettingsHelpButtonTitle);

        Assert.Equal(
            [HelpButtonStyle.Prominent, HelpButtonStyle.Compact, HelpButtonStyle.Hidden],
            group.Options.Select(o => (HelpButtonStyle)o.Value));
        Assert.Equal(HelpButtonStyle.Prominent, (HelpButtonStyle)group.Options.Single(o => o.IsSelected).Value);

        group.Options[1].SelectCommand.Execute(null);

        Assert.Equal(HelpButtonStyle.Compact, _settings.Current.HelpButtonStyle);
    }

    [Fact]
    public void HelpButtonChoice_NamesTheThreeDisplayModesInPlainGerman()
    {
        var group = CreateViewModel().Groups.Single(g => g.Title == AppResources.SettingsHelpButtonTitle);

        Assert.Equal(
            ["Prominent (unter Begrüßung)", "Kompakt (oben im Titel)", "Ausgeblendet"],
            group.Options.Select(o => o.Title));
        Assert.True(group.HasHint);
    }

    [Fact]
    public void StoredHiddenHelpButton_IsShownAsSelected()
    {
        _settings.Save(new AppSettings(HelpButtonStyle: HelpButtonStyle.Hidden));

        var group = CreateViewModel().Groups.Single(g => g.Title == AppResources.SettingsHelpButtonTitle);

        Assert.Equal(HelpButtonStyle.Hidden, (HelpButtonStyle)group.Options.Single(o => o.IsSelected).Value);
    }

    private static ChoiceGroupViewModel TextSizeGroup(AppearanceSettingsViewModel viewModel) =>
        viewModel.Groups.Single(g => g.Title == AppResources.SettingsTextScaleTitle);

    private AppearanceSettingsViewModel CreateViewModel() => new(
        _settings, new FakeDynamicColorProvider(), new FakeSystemAccessibilityService(), NullLogger<AppearanceSettingsViewModel>.Instance);
}
