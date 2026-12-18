using System.Globalization;
using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the layout rules of issue #36: compact footer and a play area that never scrolls during play.</summary>
public class GameLayoutMarkupTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    public static TheoryData<string, string[]> GameplayElements() => new()
    {
        { "ImagePuzzlePage", ["PlayingArea", "FinishedArea", "GameFooter"] },
        { "FindHugoPage", ["PlayArea", "StatusCard", "FlipButton", "ResultCard", "GameFooter"] },
        { "DiceQuizPage", ["MemorizeCard", "AnswerCard", "ManualAnswerEntry", "CollectedAnswer", "SubmitAnswerButton"] },
        { "StroopPage", ["PlayArea", "StatusCard", "StartLights", "WordCard", "ColorButtons"] },
        { "ReactionTestPage", ["PlayArea", "StatusCard", "ReactionBoard", "Board"] },
        { "SimonSaysPage", ["PlayArea", "StatusCard", "SimonPads", "Pad0", "Pad3", "ResultCard"] },
        { "DrawingPage", ["PlayArea", "StatusCard", "DrawingCanvas", "DrawingButtons", "ResultCard"] },
        { "RecallQuizPage", ["PlayArea", "StatusCard", "AnswerOptions", "FeedbackArea", "ResultCard"] },
    };

    public static TheoryData<string> GamePages() => new() { "ImagePuzzlePage", "FindHugoPage", "DiceQuizPage", "StroopPage", "SimonSaysPage", "ReactionTestPage", "DrawingPage", "RecallQuizPage" };

    [Theory]
    [MemberData(nameof(GamePages))]
    public void GamePage_PutsTheGameAreaInsideTheSharedGameFrame(string page)
    {
        // Issue #136: the shared game frame provides header, game area and footer; the game area holds notices and the game.
        var root = Load(page);
        var scaffold = Assert.Single(root.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var layout = Named(root, "GameLayout");
        var rows = layout.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal))
            .Select(e => (string?)e.Attribute("Grid.Row") ?? "0").Distinct().Order(StringComparer.Ordinal);

        Assert.Equal("GameScaffoldView.GameContent", layout.Parent!.Name.LocalName);
        Assert.Same(scaffold, layout.Parent!.Parent);
        Assert.Equal("Auto,*", (string?)layout.Attribute("RowDefinitions"));
        Assert.Equal(["0", "1"], rows);
    }

    [Theory]
    [MemberData(nameof(GameplayElements))]
    public void GamePage_NeverPutsTheActiveGameIntoAScrollView(string page, string[] names)
    {
        var root = Load(page);
        foreach (var name in names)
        {
            Assert.DoesNotContain(Named(root, name).Ancestors(), a => a.Name.LocalName == "ScrollView");
        }

        foreach (var board in root.Descendants().Where(e => e.Name.LocalName is "FindHugoBoardView" or "PuzzleBoardView" or "SquarePhotoView"))
        {
            Assert.DoesNotContain(board.Ancestors(), a => a.Name.LocalName == "ScrollView");
        }
    }

    [Theory]
    [MemberData(nameof(GamePages))]
    public void GameFooter_UsesTheCompactButtonStyles(string page)
    {
        // Issue #136: only games with their own action have a footer; it lives in the footer slot of the game frame.
        var root = Load(page);
        var footers = root.Descendants().Where(e => e.Parent?.Name.LocalName == "GameScaffoldView.FooterContent").ToList();
        if (page is "DiceQuizPage" or "StroopPage" or "SimonSaysPage" or "ReactionTestPage" or "RecallQuizPage")
        {
            Assert.Empty(footers);
            return;
        }

        var footer = Assert.Single(footers);
        var styles = footer.Elements().Select(e => (string?)e.Attribute("Style")).ToList();

        Assert.NotEmpty(styles);
        Assert.All(styles, st => Assert.StartsWith("{StaticResource GameFooter", st, StringComparison.Ordinal));
    }

    [Fact]
    public void FindHugo_KeepsTheFlipButtonAboveTheCardTableAtAllTimes()
    {
        var root = Load("FindHugoPage");
        var elements = root.Descendants().ToList();
        var flip = Named(root, "FlipButton");
        var board = Assert.Single(elements, e => e.Name.LocalName == "FindHugoBoardView").Parent!;

        // Issue #136: "Karten umdrehen" moved into the footer of the game frame.
        Assert.Contains(Named(root, "GameFooter"), flip.Ancestors());
        Assert.Equal("GameScaffoldView.FooterContent", Named(root, "GameFooter").Parent!.Name.LocalName);
        Assert.True(elements.IndexOf(board) < elements.IndexOf(flip));
        Assert.Equal("1", (string?)board.Attribute("Grid.Row"));
        Assert.Equal("Auto,*,Auto", (string?)Named(root, "PlayArea").Attribute("RowDefinitions"));
    }

    [Fact]
    public void BilderPuzzle_GivesTheBoardTheRemainingSpace()
    {
        var root = Load("ImagePuzzlePage");
        var board = Assert.Single(root.Descendants(), e => e.Name.LocalName == "PuzzleBoardView").Parent!;

        Assert.Equal("Auto,*", (string?)Named(root, "PlayingArea").Attribute("RowDefinitions"));
        Assert.Equal("1", (string?)board.Attribute("Grid.Row"));
    }

    [Fact]
    public void Durchgeruettelt_KeepsTheAnswerActionsBelowTheSuggestions()
    {
        var root = Load("DiceQuizPage");
        var card = Named(root, "AnswerCard");
        var grid = Assert.Single(card.Elements(), e => e.Name.LocalName == "Grid");

        Assert.Equal("Auto,*,Auto", (string?)grid.Attribute("RowDefinitions"));
        Assert.Equal("1", (string?)Named(root, "AnswerOptionsScroll").Attribute("Grid.Row"));
        Assert.Equal("2", (string?)Named(root, "ManualAnswerEntry").Ancestors().First(a => a.Parent == grid).Attribute("Grid.Row"));
    }

    [Fact]
    public void Durchgeruettelt_ScrollsOnlyInsideThePlayAreaAndKeepsContinueAndAnswerPinned()
    {
        var root = Load("DiceQuizPage");
        var memorize = Named(root, "MemorizeScroll");
        var continueButton = Assert.Single(root.Descendants(), e => (string?)e.Attribute("Command") == "{Binding ContinueCommand}");

        Assert.Contains(Named(root, "MemorizeCard"), memorize.Ancestors());
        Assert.Contains(memorize, Named(root, "ItemTable").Ancestors());
        Assert.DoesNotContain(continueButton.Ancestors(), a => a.Name.LocalName == "ScrollView");
        Assert.Equal("{StaticResource GameChipButton}", (string?)Named(root, "AnswerOptions").Descendants().Single(e => e.Name.LocalName == "Button").Attribute("Style"));
        Assert.Equal("{Binding ShowSubmitButton}", (string?)Named(root, "SubmitAnswerButton").Attribute("IsVisible"));
        Assert.Same(Named(root, "CollectedAnswer").Parent, Named(root, "ManualAnswerEntry").Parent);
    }

    [Fact]
    public void Durchgeruettelt_ResultListsTheSoundsAsTappableRowsWithASpeakerAndAPlayingState()
    {
        var root = Load("DiceQuizPage");
        var template = Assert.Single(root.Descendants(), e => (string?)e.Attribute(X + "Key") == "SoundSampleTemplate");
        var row = Assert.Single(template.Elements(), e => e.Name.LocalName == "Border");
        var tap = Assert.Single(row.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer");
        var playing = Assert.Single(row.Descendants(), e => e.Name.LocalName == "DataTrigger");

        Assert.Equal("{StaticResource ListItemBorder}", (string?)row.Attribute("Style"));
        Assert.Equal("{Binding AccessibleName}", (string?)row.Attribute("SemanticProperties.Description"));
        Assert.Equal("{Binding PlayCommand}", (string?)tap.Attribute("Command"));
        Assert.Contains(row.Descendants(), e => (string?)e.Attribute("Text") == "{x:Static res:Icons.VolumeUp}");
        Assert.Equal("{Binding IsPlaying}", (string?)playing.Attribute("Binding"));
        Assert.Equal(
            ["BackgroundColor", "Stroke", "StrokeThickness"],
            playing.Elements().Select(e => (string?)e.Attribute("Property")).Order(StringComparer.Ordinal));
        Assert.All(
            playing.Elements().Select(e => (string?)e.Attribute("Value")).Where(v => v!.StartsWith('{')),
            v => Assert.StartsWith("{DynamicResource ", v, StringComparison.Ordinal));
    }

    [Fact]
    public void Durchgeruettelt_ResultShowsTheSearchedAndTheChosenSoundsInsideTheResultCard()
    {
        var root = Load("DiceQuizPage");
        var review = Named(root, "SampleReview");
        var searched = Named(root, "SearchedSamples");
        var chosen = Named(root, "ChosenSamples");

        Assert.Contains(Named(root, "ResultCard"), review.Ancestors());
        Assert.Equal("{Binding ShowsSampleReview}", (string?)review.Attribute("IsVisible"));
        Assert.Contains(searched, review.Descendants());
        Assert.Equal("{Binding TargetSamples}", (string?)searched.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{Binding ChosenSamples}", (string?)chosen.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{Binding ShowsChosenSamples}", (string?)chosen.Attribute("IsVisible"));
        Assert.All([searched, chosen], l => Assert.Equal("{StaticResource SoundSampleTemplate}", (string?)l.Attribute("BindableLayout.ItemTemplate")));
        Assert.DoesNotContain(review.Descendants(), e => e.Name.LocalName == "Button");
    }

    [Fact]
    public void GameChrome_IsTighterThanThePageChromeButKeepsTappableButtons()
    {
        var styles = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!;
        var minHeight = double.Parse(Assert.Single(styles.Elements(), e => (string?)e.Attribute(X + "Key") == "GameButtonMinHeight").Value, CultureInfo.InvariantCulture);
        var spacing = XDocument.Load(Path.Combine(AppContext.BaseDirectory, "Themes", "Spacing.xaml")).Root!;
        double Bottom(string key) => double.Parse(Assert.Single(spacing.Elements(), e => (string?)e.Attribute(X + "Key") == key).Value.Split(',')[^1], CultureInfo.InvariantCulture);

        Assert.InRange(minHeight, 44, 56);
        Assert.True(Bottom("GamePagePadding") < Bottom("PagePadding"));
    }

    private static XElement Load(string page) => XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", $"{page}.xaml")).Root!;

    private static XElement Named(XElement root, string name) =>
        Assert.Single(root.Descendants(), e => (string?)e.Attribute(X + "Name") == name);
}
