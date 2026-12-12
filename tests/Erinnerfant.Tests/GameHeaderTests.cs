using System.Xml.Linq;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Quiz;
using Erinnerfant.ViewModels;

namespace Erinnerfant.Tests;

/// <summary>Guards the shared game header of issue #36: game name left, the tappable active player right.</summary>
public class GameHeaderTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    public static TheoryData<string, string> GamePages() => new()
    {
        { "ImagePuzzlePage", "PuzzleTitle" },
        { "FindHugoPage", "FindHugoTitle" },
        { "DiceQuizPage", "DiceQuizTitle" },
        { "SimonSaysPage", "SimonSaysTitle" },
    };

    [Fact]
    public void PlayerChip_NamesThePlayerAndOffersTheSwitch()
    {
        var bar = new PlayerBarViewModel(() => Task.CompletedTask) { Player = new ActivePlayer(PlayerKind.MainUser, "Martin", null) };

        Assert.True(bar.HasPlayer);
        Assert.Equal("Martin", bar.Name);
        Assert.Equal("Spieler wechseln: Martin", bar.AccessibleText);
    }

    [Fact]
    public void PlayerChip_StaysHiddenUntilSomeonePlays()
    {
        var bar = new PlayerBarViewModel(() => Task.CompletedTask);

        Assert.False(bar.HasPlayer);
        Assert.Equal(string.Empty, bar.Name);
    }

    [Fact]
    public async Task TappingThePlayerChip_AsksWhoIsPlayingAgain()
    {
        var asked = 0;
        var bar = new PlayerBarViewModel(() =>
        {
            asked++;
            return Task.CompletedTask;
        })
        { Player = new ActivePlayer(PlayerKind.Guest, "Gast", null) };

        await bar.SwitchCommand.ExecuteAsync(null);

        Assert.Equal(1, asked);
        Assert.Equal("Spieler wechseln: Gast", bar.AccessibleText);
    }

    [Theory]
    [MemberData(nameof(GamePages))]
    public void GamePage_ShowsTheSharedHeaderInTheTitleBarInsteadOfAPlayerBar(string page, string title)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", $"{page}.xaml")).Root!;
        var titleView = Assert.Single(root.Elements(), e => e.Name.LocalName == "Shell.TitleView");
        var header = Assert.Single(titleView.Elements());

        Assert.Equal("GameHeaderView", header.Name.LocalName);
        Assert.Equal("GameHeader", (string?)header.Attribute(X + "Name"));
        Assert.Equal($"{{x:Static strings:AppResources.{title}}}", (string?)header.Attribute("GameName"));
        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName == "PlayerBar");
        Assert.Contains("GameHeader.BindingContext = viewModel.PlayerBar;", File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Views", $"{page}.xaml.cs")), StringComparison.Ordinal);
    }

    [Fact]
    public void HeaderMarkup_PutsTheNameLeftAndTheTappablePlayerRight()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "GameHeaderView.xaml")).Root!;
        var grid = Assert.Single(root.Elements());
        var name = Assert.Single(grid.Elements(), e => (string?)e.Attribute(X + "Name") == "GameNameLabel");
        var chip = Assert.Single(grid.Elements(), e => (string?)e.Attribute(X + "Name") == "PlayerChip");

        Assert.Equal("*,Auto", (string?)grid.Attribute("ColumnDefinitions"));
        Assert.Null(name.Attribute("Grid.Column"));
        Assert.Equal("1", (string?)chip.Attribute("Grid.Column"));
        Assert.Equal("{Binding Name}", (string?)chip.Attribute("Text"));
        Assert.Equal("{Binding SwitchCommand}", (string?)chip.Attribute("Command"));
        Assert.Equal("{Binding AccessibleText}", (string?)chip.Attribute("SemanticProperties.Description"));
        Assert.Equal("{Binding HasPlayer}", (string?)chip.Attribute("IsVisible"));
    }

    [Fact]
    public void PlayerChip_KeepsASeniorFriendlyTouchTarget()
    {
        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var chip = Assert.Single(styles.Elements(), e => (string?)e.Attribute(X + "Key") == "GameHeaderPlayerChip");
        var minHeight = chip.Elements().Single(e => (string?)e.Attribute("Property") == "MinimumHeightRequest");

        Assert.True(double.Parse((string)minHeight.Attribute("Value")!, System.Globalization.CultureInfo.InvariantCulture) >= 44);
    }
}
