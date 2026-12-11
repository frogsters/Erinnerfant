using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Erinnerfant.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

public class AppearanceSettingsViewModelTests
{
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
