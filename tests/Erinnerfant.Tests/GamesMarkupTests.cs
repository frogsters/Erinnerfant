using System.Xml.Linq;
using Erinnerfant.Services.Quiz;

namespace Erinnerfant.Tests;

/// <summary>Guards the game pages of issues #26 and #27.</summary>
public class GamesMarkupTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2009/xaml";

    [Fact]
    public void PuzzlePage_KeepsWhoIsPlayingOverEverything()
    {
        var root = Content("ImagePuzzlePage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();

        Assert.Equal("GameScaffoldView", layers[0].Name.LocalName);
        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding PlayerPicker}", (string?)layers[^1].Attribute("BindingContext"));
    }

    [Fact]
    public void PuzzlePage_OffersRotateInTheFooterOnlyWhilePlaying()
    {
        // Issue #136: "Später weiter" and "Beenden" live in the pause overlay (and, depending on "Handy-Erfahrung", in the scaffold footer).
        var footer = Assert.Single(Content("ImagePuzzlePage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "GameFooter");
        var commands = footer.Elements().Select(e => (string?)e.Attribute("Command")).ToList();
        var elements = Content("ImagePuzzlePage.xaml").Descendants().ToList();

        Assert.Equal("{Binding IsPlaying}", (string?)footer.Attribute("IsVisible"));
        Assert.Equal(["{Binding RotateCommand}"], commands);
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Command") is "{Binding ContinueLaterCommand}" or "{Binding EndGameCommand}");
    }

    [Fact]
    public void PuzzlePage_KeepsTheSolvedPictureWholeAboveTheResult()
    {
        var elements = Content("ImagePuzzlePage.xaml").Descendants().ToList();
        var picture = Assert.Single(elements, e => e.Name.LocalName == "SquarePhotoView");
        var frame = picture.Parent!;
        var result = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "ResultCard");

        Assert.Equal("{Binding PhotoFile}", (string?)picture.Attribute("PhotoFile"));
        Assert.Equal("{Binding ShowsSolvedPicture}", (string?)frame.Attribute("IsVisible"));
        Assert.True(elements.IndexOf(frame) < elements.IndexOf(result));
        Assert.Same(result.Parent, frame.Parent);
    }

    [Fact]
    public void PuzzlePage_OffersNoSwipeToDismiss()
    {
        Assert.DoesNotContain(Content("ImagePuzzlePage.xaml").Descendants(), e => e.Name.LocalName is "SwipeGestureRecognizer" or "SwipeView");
    }

    [Fact]
    public void StartPage_OffersTheOpenGameAfterTheTodayCard()
    {
        var elements = Content("MainPage.xaml").DescendantsAndSelf().ToList();
        var openGame = elements.FindIndex(e => (string?)e.Attribute("IsVisible") == "{Binding OpenGame.HasOpenGame}");
        var diary = elements.FindIndex(e => e.Name.LocalName == "TodayPanelView");

        Assert.True(diary >= 0 && diary < openGame);
    }

    [Fact]
    public void FindHugoPage_FollowsTheGameLayoutWithTheCardTableAboveTheResult()
    {
        var root = Content("FindHugoPage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();
        var elements = root.Descendants().ToList();
        var board = Assert.Single(elements, e => e.Name.LocalName == "FindHugoBoardView");
        var result = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "ResultCard");
        var footer = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "GameFooter");

        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding RevealCardCommand}", (string?)board.Attribute("RevealCommand"));
        Assert.Equal("{Binding ShowsBoard}", (string?)board.Parent!.Attribute("IsVisible"));
        Assert.True(elements.IndexOf(board) < elements.IndexOf(result));
        Assert.Equal("{Binding IsPlaying}", (string?)footer.Attribute("IsVisible"));
        Assert.Contains(elements, e => (string?)e.Attribute("Command") == "{Binding FlipCardsCommand}" && (string?)e.Attribute("IsVisible") == "{Binding CanFlipByHand}");
        Assert.DoesNotContain(elements, e => e.Name.LocalName is "SwipeGestureRecognizer" or "SwipeView");
    }

    [Fact]
    public void DiceQuizPage_FollowsTheGameLayoutWithItemsAnswersAndResult()
    {
        var root = Content("DiceQuizPage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();
        var elements = root.Descendants().ToList();
        string? Named(string name, string attribute) => (string?)Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name).Attribute(attribute);

        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding IsBriefing}", Named("BriefingCard", "IsVisible"));
        Assert.DoesNotContain(elements, e => (string?)e.Attribute(X + "Name") == "ModeChoice");
        Assert.Equal("{Binding BriefingHeadline}", Named("BriefingHeadline", "Text"));
        Assert.Equal("{Binding ShowsVisualItems}", Named("ItemTable", "IsVisible"));
        Assert.Equal("{Binding IsAnswering}", Named("AnswerCard", "IsVisible"));
        Assert.Equal("{Binding IsFinished}", Named("ResultCard", "IsVisible"));
        Assert.Equal("WrapLayout", Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "ItemTable").Name.LocalName);
        Assert.Equal("WrapLayout", Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "AnswerOptions").Name.LocalName);
        Assert.DoesNotContain(elements, e => e.Name.LocalName == "FlexLayout");
        Assert.Contains(elements, e => e.Name.LocalName == "DiceQuizItemView");
        Assert.Contains(elements, e => e.Name.LocalName == "MicrophoneIconButton" && (string?)e.Attribute("Command") == "{Binding SpeakCommand}");
        Assert.Contains(elements, e => (string?)e.Attribute("Command") == "{Binding ReplaySoundCommand}");
    }

    [Fact]
    public void DiceQuizPage_HidesTheKeyboardFieldWhileSuggestionsAreShown()
    {
        var root = Content("DiceQuizPage.xaml");
        var elements = root.Descendants().ToList();
        string? Named(string name, string attribute) => (string?)Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name).Attribute(attribute);

        Assert.Equal("{Binding ShowManualTextInput}", Named("ManualAnswerEntry", "IsVisible"));
        Assert.Equal("{Binding HasCollectedAnswer}", Named("CollectedAnswer", "IsVisible"));
        Assert.Equal("{Binding AnswerText}", Named("CollectedAnswer", "Text"));
        Assert.Contains(elements, e => e.Name.LocalName == "MicrophoneIconButton");
    }

    [Theory]
    [InlineData("ImagePuzzlePage.xaml")]
    [InlineData("FindHugoPage.xaml")]
    [InlineData("DiceQuizPage.xaml")]
    [InlineData("StroopPage.xaml")]
    [InlineData("SimonSaysPage.xaml")]
    [InlineData("ReactionTestPage.xaml")]
    [InlineData("DrawingPage.xaml")]
    public void GamePages_AskBeforeTheBackButtonLeavesARunningRound(string page)
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", page)).Root!;
        var scaffold = Assert.Single(root.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var codeBehind = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Views", page + ".cs"));

        // Issue #136: back opens the pause overlay of the shared game frame while a round runs.
        Assert.DoesNotContain(root.Descendants(), e => e.Name.LocalName == "BackButtonBehavior");
        Assert.Equal("{Binding Scaffold}", (string?)scaffold.Attribute("Scaffold"));
        Assert.Equal("False", (string?)root.Attribute("Shell.NavBarIsVisible"));
        Assert.Contains("protected override bool OnBackButtonPressed()", codeBehind, StringComparison.Ordinal);
        Assert.Contains("Scaffold.HandleBackAsync()", codeBehind, StringComparison.Ordinal);
    }

    [Fact]
    public void GamesPage_HidesTheDecorativeBackgroundWithoutDecorations()
    {
        var root = Content("GamesPage.xaml");
        var background = root.Elements().First();

        // Issue #61: the illustrated background follows ShowDecorations, so the simple view and high contrast show the plain page.
        Assert.Equal("Image", background.Name.LocalName);
        Assert.Equal("{Binding BackgroundFile}", (string?)background.Attribute("Source"));
        Assert.Equal("{Binding ShowDecorations}", (string?)background.Attribute("IsVisible"));
        Assert.Single(root.Descendants(), e => (string?)e.Attribute("Source") == "{Binding BackgroundFile}");
    }

    [Fact]
    public void GamesPage_LaysTheGameTilesOutTwoPerRow()
    {
        var elements = Content("GamesPage.xaml").DescendantsAndSelf().ToList();
        var grid = Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == "GameTiles");
        var tile = grid.Descendants().First(e => e.Name.LocalName == "Border");

        Assert.Equal("Grid", grid.Name.LocalName);
        Assert.Equal("{StaticResource TwoColumnTileGrid}", (string?)grid.Attribute("Style"));
        Assert.Equal("{Binding Tiles}", (string?)grid.Attribute("BindableLayout.ItemsSource"));
        Assert.Equal("{Binding GridRow}", (string?)tile.Attribute("Grid.Row"));
        Assert.Equal("{Binding GridColumn}", (string?)tile.Attribute("Grid.Column"));

        // The compact layout stays the two-column tile; the wide layout is one horizontal row per game (issue #41).
        var layouts = tile.Elements().Single(e => e.Name.LocalName == "Grid").Elements().Where(e => e.Name.LocalName == "Grid").ToList();
        Assert.Equal(["{Binding IsCompact}", "{Binding IsWide}"], layouts.Select(l => (string?)l.Attribute("IsVisible")));
        Assert.Equal("112,*", (string?)layouts[1].Attribute("ColumnDefinitions"));
        foreach (var layout in layouts)
        {
            Assert.Contains(layout.Descendants(), e => (string?)e.Attribute("Text") == "{Binding Title}");
            Assert.Contains(layout.Descendants(), e => (string?)e.Attribute("Text") == "{Binding LevelText}");
            // The compact "Spielen" cue is a visual hint only; the whole tile starts the game (issue #56).
            var cues = layout.Descendants().Where(e => e.Name.LocalName == "Border" && (string?)e.Attribute("Style") == "{StaticResource CompactTileStartCue}").ToList();
            Assert.Single(cues);
            Assert.Equal("{x:Static strings:AppResources.GamesPlayCue}", (string?)cues[0].Elements().Single().Attribute("Text"));
            Assert.DoesNotContain(layout.Descendants(), e => e.Name.LocalName == "Button");
        }
    }

    [Fact]
    public void GamesPage_StartsTheGameFromTheWholeTileLikeTheSurpriseTile()
    {
        var grid = Assert.Single(Content("GamesPage.xaml").Descendants(), e => (string?)e.Attribute(X + "Name") == "GameTiles");
        var tile = grid.Descendants().First(e => e.Name.LocalName == "Border");
        var recognizers = tile.Elements().Single(e => e.Name.LocalName == "Border.GestureRecognizers");
        var content = tile.Elements().Single(e => e.Name.LocalName == "Grid");

        Assert.Equal("{Binding PlayCommand}", (string?)recognizers.Elements().Single(e => e.Name.LocalName == "TapGestureRecognizer").Attribute("Command"));
        Assert.Equal("{Binding AccessibleText}", (string?)tile.Attribute("SemanticProperties.Description"));

        // No inner control handles taps itself, so a tap anywhere on the tile starts the game exactly once.
        Assert.Equal("True", (string?)content.Attribute("InputTransparent"));
        Assert.Single(tile.Descendants(), e => e.Name.LocalName == "TapGestureRecognizer");
        Assert.DoesNotContain(tile.Descendants(), e => e.Name.LocalName == "Button" || (e.Name.LocalName != "TapGestureRecognizer" && e.Attribute("Command") is not null));
    }

    [Fact]
    public void GamesPage_ShowsTheCompactStartCueSpielenInsteadOfLosGehts()
    {
        var cues = Content("GamesPage.xaml").Descendants()
            .Where(e => e.Name.LocalName == "Label" && (string?)e.Attribute("Style") == "{StaticResource CompactTileStartCueLabel}")
            .ToList();

        Assert.Equal(2, cues.Count);
        Assert.All(cues, c => Assert.Equal("{x:Static strings:AppResources.GamesPlayCue}", (string?)c.Attribute("Text")));
        Assert.Equal("Spielen", Erinnerfant.Resources.Strings.AppResources.GamesPlayCue);
        Assert.Equal("Los geht's", Erinnerfant.Resources.Strings.AppResources.PuzzleStartButton);
    }

    [Fact]
    public void GamesPage_FollowsTheColumnCountOfTheTextSize()
    {
        var codeBehind = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("CodeBehind", "Views", "GamesPage.xaml.cs"));

        Assert.Contains("_viewModel.Activate();", codeBehind, StringComparison.Ordinal);
        Assert.Contains("_viewModel.Deactivate();", codeBehind, StringComparison.Ordinal);
        Assert.Contains("GameTiles.ColumnDefinitions = columns;", codeBehind, StringComparison.Ordinal);
        Assert.Contains("GameTiles.RowDefinitions = rows;", codeBehind, StringComparison.Ordinal);
        Assert.Contains("_viewModel.TileColumns", codeBehind, StringComparison.Ordinal);
    }

    [Fact]
    public void TwoColumnTileGrid_PutsTwoTilesSideBySide()
    {
        var setters = XamlStyles.Find("TwoColumnTileGrid").Elements()
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string?)e.Attribute("Value"));

        Assert.Equal("*,*", setters["ColumnDefinitions"]);
    }

    [Fact]
    public void CompactTileStartCue_LooksLikeTheFormerPrimaryStartButton()
    {
        var setters = XamlStyles.Find("CompactTileStartCue").Elements()
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string?)e.Attribute("Value"));

        Assert.Equal("{DynamicResource Primary}", setters["BackgroundColor"]);
    }

    [Fact]
    public void PlayerPicker_ShowsMainUserAndGuestSideBySide()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "PlayerPickerView.xaml")).Root!;
        var grid = Assert.Single(root.Descendants(), e => (string?)e.Attribute(X + "Name") == "PlayerTiles");
        var tiles = grid.Elements().Where(e => e.Name.LocalName == "Border").ToList();

        Assert.Equal("{StaticResource TwoColumnTileGrid}", (string?)grid.Attribute("Style"));
        Assert.Equal(2, tiles.Count);
        Assert.Null(tiles[0].Attribute("Grid.Column"));
        Assert.Equal("1", (string?)tiles[1].Attribute("Grid.Column"));
        Assert.Equal("{Binding ChooseMainUserCommand}", (string?)tiles[0].Descendants().Single(e => e.Name.LocalName == "TapGestureRecognizer").Attribute("Command"));
        Assert.Equal("{Binding ChooseGuestCommand}", (string?)tiles[1].Descendants().Single(e => e.Name.LocalName == "TapGestureRecognizer").Attribute("Command"));
        Assert.Contains(tiles[0].Descendants(), e => (string?)e.Attribute("Text") == "{Binding MainUserName}");
        Assert.Contains(tiles[1].Descendants(), e => (string?)e.Attribute("Text") == "{Binding GuestName}");
        Assert.All(tiles, t => Assert.Equal("{StaticResource SettingsTileMinHeight}", (string?)t.Attribute("MinimumHeightRequest")));
    }

    [Fact]
    public void PlayerPicker_OffersTheLevelAsLargeStepperAboveThePlayerTiles()
    {
        var root = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Controls", "PlayerPickerView.xaml")).Root!;
        var stack = Assert.Single(root.Descendants(), e => e.Name.LocalName == "VerticalStackLayout" && (string?)e.Attribute("Style") == "{StaticResource PageLayout}");
        var children = stack.Elements().ToList();
        var selector = Assert.Single(children, e => (string?)e.Attribute(X + "Name") == "LevelSelector");
        var buttons = selector.Descendants().Where(e => e.Name.LocalName == "Button").ToList();

        Assert.Equal("{Binding IsLevelSelectorVisible}", (string?)selector.Attribute("IsVisible"));
        Assert.True(children.IndexOf(selector) < children.FindIndex(e => (string?)e.Attribute(X + "Name") == "PlayerTiles"));
        Assert.Equal(["{Binding DecreaseLevelCommand}", "{Binding IncreaseLevelCommand}"], buttons.Select(b => (string?)b.Attribute("Command")));
        Assert.All(buttons, b => Assert.Equal("{StaticResource LevelStepperButton}", (string?)b.Attribute("Style")));
        Assert.All(buttons, b => Assert.False(string.IsNullOrEmpty((string?)b.Attribute("SemanticProperties.Description"))));
        Assert.Contains(selector.Descendants(), e => (string?)e.Attribute("Text") == "{Binding SelectedLevelText}");
        Assert.Contains(selector.Descendants(), e => (string?)e.Attribute("Text") == "{Binding RecommendedLevelText}");
    }

    [Fact]
    public void LevelStepperButton_IsAtLeastAsLargeAsTheMinimumTouchTarget()
    {
        var setters = XamlStyles.Find("LevelStepperButton").Elements()
            .ToDictionary(e => (string)e.Attribute("Property")!, e => (string?)e.Attribute("Value"));

        Assert.Equal("{StaticResource StepperButtonSize}", setters["MinimumHeightRequest"]);
        Assert.Equal("{StaticResource StepperButtonSize}", setters["MinimumWidthRequest"]);
        var size = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Styles", "Styles.xaml")).Root!.Elements()
            .Single(e => e.Name.LocalName == "Double" && (string?)e.Attribute(X + "Key") == "StepperButtonSize");
        Assert.True(double.Parse(size.Value, System.Globalization.CultureInfo.InvariantCulture) >= 56);
    }

    [Fact]
    public void GamesPage_PutsSurpriseMeAcrossBothColumnsAboveTheGameTiles()
    {
        var page = Assert.Single(Content("GamesPage.xaml").Descendants(), e => e.Name.LocalName == "VerticalStackLayout" && (string?)e.Attribute("Style") == "{StaticResource PageLayout}");
        var children = page.Elements().ToList();
        var surprise = children[0];
        var tiles = children.FindIndex(e => (string?)e.Attribute(X + "Name") == "GameTiles");

        Assert.Equal("SurpriseTile", (string?)surprise.Attribute(X + "Name"));
        Assert.Equal("{Binding SurpriseCommand}", (string?)surprise.Descendants().Single(e => e.Name.LocalName == "TapGestureRecognizer").Attribute("Command"));
        Assert.Null(surprise.Attribute("HorizontalOptions"));
        Assert.True(tiles > 0);
    }

    [Fact]
    public void GamesPage_ShowsNoIntroTextAboveSurpriseMe()
    {
        var elements = Content("GamesPage.xaml").Descendants().ToList();

        Assert.DoesNotContain(elements, e => ((string?)e.Attribute("Text"))?.Contains("GamesIntro", StringComparison.Ordinal) == true);
        Assert.Equal("SurpriseTile", (string?)elements.First(e => e.Name.LocalName == "Border").Attribute(X + "Name"));
    }

    [Fact]
    public void StroopPage_FollowsTheGameFrameWithGantryWordColorButtonsAndStatusPill()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "StroopPage.xaml")).Root!;
        var root = Content("StroopPage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();
        var elements = root.Descendants().ToList();
        XElement Named(string name) => Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name);
        var header = Assert.Single(page.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var buttons = Named("ColorButtons").Elements().Where(e => e.Name.LocalName == "Button").ToList();

        Assert.Equal("{Binding Scaffold}", (string?)header.Attribute("Scaffold"));
        Assert.DoesNotContain(page.Descendants(), e => e.Name.LocalName == "GameHeaderView");
        Assert.Equal("GameScaffoldView", layers[0].Name.LocalName);
        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding IsBriefing}", (string?)Named("BriefingCard").Attribute("IsVisible"));
        Assert.Equal("StroopStartLightsView", Named("StartLights").Name.LocalName);
        Assert.Equal("{Binding LitLights}", (string?)Named("StartLights").Attribute("LitCount"));
        Assert.Equal("{Binding ActiveLights}", (string?)Named("StartLights").Attribute("ActiveCount"));
        Assert.Equal("{Binding WordInk, Converter={StaticResource StroopInk}}", (string?)Named("ColorWord").Attribute("TextColor"));
        Assert.Equal(4, buttons.Count);
        Assert.All(buttons, b => Assert.Equal("{Binding ChooseColorCommand}", (string?)b.Attribute("Command")));
        Assert.All(buttons, b => Assert.StartsWith("{Binding ColorOptions[", (string?)b.Attribute("SemanticProperties.Description"), StringComparison.Ordinal));
        Assert.All(buttons, b => Assert.Null(b.Attribute("IsEnabled")));
        // Issue #136: the progress moved into the status pill; "Beenden" lives in the pause overlay.
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Command") == "{Binding EndGameCommand}");
        Assert.True(elements.IndexOf(Named("StartLights")) < elements.IndexOf(Named("WordCard")));
        Assert.True(elements.IndexOf(Named("WordCard")) < elements.IndexOf(Named("ColorButtons")));
    }

    [Fact]
    public void SimonSaysPage_FollowsTheGameFrameWithFourLitPadsAndStatusPill()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "SimonSaysPage.xaml")).Root!;
        var root = Content("SimonSaysPage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();
        var elements = root.Descendants().ToList();
        XElement Named(string name) => Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name);
        var header = Assert.Single(page.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var pads = Named("SimonPads").Elements().Where(e => e.Name.LocalName == "Button").ToList();

        Assert.Equal("{Binding Scaffold}", (string?)header.Attribute("Scaffold"));
        Assert.DoesNotContain(page.Descendants(), e => e.Name.LocalName == "GameHeaderView");
        Assert.Equal("GameScaffoldView", layers[0].Name.LocalName);
        Assert.Equal("{Binding BackgroundFile}", (string?)page.Descendants().Single(e => e.Name.LocalName == "Image").Attribute("Source"));
        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding IsBriefing}", (string?)Named("BriefingCard").Attribute("IsVisible"));
        Assert.Equal("*,*", (string?)Named("SimonPads").Attribute("ColumnDefinitions"));
        Assert.Equal("*,*", (string?)Named("SimonPads").Attribute("RowDefinitions"));
        Assert.Equal(4, pads.Count);
        for (var i = 0; i < pads.Count; i++)
        {
            var pad = pads[i];
            var lit = Assert.Single(pad.Descendants(), e => e.Name.LocalName == "DataTrigger");
            Assert.Equal("{Binding TapPadCommand}", (string?)pad.Attribute("Command"));
            Assert.Equal($"{{Binding Pads[{i}]}}", (string?)pad.Attribute("CommandParameter"));
            Assert.Equal($"{{Binding Pads[{i}].Description}}", (string?)pad.Attribute("SemanticProperties.Description"));
            Assert.Equal($"{{Binding Pads[{i}].Symbol}}", (string?)pad.Attribute("Text"));
            Assert.Equal($"{{Binding Pads[{i}].IsLit}}", (string?)lit.Attribute("Binding"));
            Assert.Contains(lit.Elements(), e => (string?)e.Attribute("Property") == "BackgroundColor" && ((string?)e.Attribute("Value"))!.Contains("ConverterParameter=Lit", StringComparison.Ordinal));
            Assert.Null(pad.Attribute("IsEnabled"));
        }

        // Issue #136: the progress moved into the status pill; "Beenden" lives in the pause overlay.
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Command") == "{Binding EndGameCommand}");
        Assert.True(elements.IndexOf(Named("StatusCard")) < elements.IndexOf(Named("SimonPads")));
    }

    [Fact]
    public void ReactionTestPage_FollowsTheGameFrameWithTheDarkBoardAndStatusPill()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "ReactionTestPage.xaml")).Root!;
        var root = Content("ReactionTestPage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();
        var elements = root.Descendants().ToList();
        XElement Named(string name) => Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name);
        var header = Assert.Single(page.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var board = Named("Board");

        Assert.Equal("{Binding Scaffold}", (string?)header.Attribute("Scaffold"));
        Assert.DoesNotContain(page.Descendants(), e => e.Name.LocalName == "GameHeaderView");
        Assert.Equal("GameScaffoldView", layers[0].Name.LocalName);
        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding IsBriefing}", (string?)Named("BriefingCard").Attribute("IsVisible"));
        Assert.Equal("ReactionBoardView", board.Name.LocalName);
        Assert.Same(Named("ReactionBoard"), board.Parent);
        Assert.Equal("1", (string?)Named("ReactionBoard").Attribute("Grid.Row"));
        Assert.Equal("{Binding TapTargetCommand}", (string?)board.Attribute("TargetTappedCommand"));
        Assert.Equal("{Binding TapBoardCommand}", (string?)board.Attribute("BoardTappedCommand"));
        Assert.Equal("{Binding IsTargetVisible}", (string?)board.Attribute("IsTargetVisible"));
        Assert.Equal("{Binding IsFlashVisible}", (string?)board.Attribute("IsFlashVisible"));
        Assert.Equal("{Binding BoardDescription}", (string?)board.Attribute("SemanticProperties.Description"));
        // Issue #136: the progress moved into the status pill; "Beenden" lives in the pause overlay.
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Command") == "{Binding EndGameCommand}");
        Assert.True(elements.IndexOf(Named("StatusCard")) < elements.IndexOf(Named("ReactionBoard")));
    }

    [Fact]
    public void DrawingPage_FollowsTheGameFrameWithSquareSheetDrawingButtonsAndStatusPill()
    {
        var page = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", "DrawingPage.xaml")).Root!;
        var root = Content("DrawingPage.xaml");
        var layers = root.Elements().Where(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal)).ToList();
        var elements = root.Descendants().ToList();
        XElement Named(string name) => Assert.Single(elements, e => (string?)e.Attribute(X + "Name") == name);
        var header = Assert.Single(page.Descendants(), e => e.Name.LocalName == "GameScaffoldView");
        var canvas = Named("DrawingCanvas");
        var buttons = Named("DrawingButtons").Elements().Where(e => e.Name.LocalName == "Button").ToList();

        Assert.Equal("{Binding Scaffold}", (string?)header.Attribute("Scaffold"));
        Assert.DoesNotContain(page.Descendants(), e => e.Name.LocalName == "GameHeaderView");
        Assert.Equal("GameScaffoldView", layers[0].Name.LocalName);
        Assert.Equal("PlayerPickerView", layers[^1].Name.LocalName);
        Assert.Equal("{Binding IsBriefing}", (string?)Named("BriefingCard").Attribute("IsVisible"));
        Assert.Equal("DrawingCanvasView", canvas.Name.LocalName);
        Assert.Equal("{Binding Sketch}", (string?)canvas.Attribute("Sketch"));
        Assert.Equal("{Binding Template}", (string?)canvas.Attribute("Template"));
        Assert.Equal("{Binding GuideMode}", (string?)canvas.Attribute("GuideMode"));
        Assert.Equal("{Binding CanvasDescription}", (string?)canvas.Attribute("SemanticProperties.Description"));
        Assert.Equal(["{Binding ClearCommand}", "{Binding FinishCommand}"], buttons.Select(b => (string?)b.Attribute("Command")));
        Assert.All(buttons, b => Assert.NotNull(b.Attribute("SemanticProperties.Description")));
        // Issue #136: the progress moved into the status pill; "Beenden" lives in the pause overlay.
        Assert.DoesNotContain(elements, e => (string?)e.Attribute("Command") == "{Binding EndGameCommand}");
        Assert.True(elements.IndexOf(Named("StatusCard")) < elements.IndexOf(canvas));
        Assert.Equal("GameScaffoldView.FooterContent", Named("DrawingButtons").Parent!.Name.LocalName);
        Assert.Equal("{Binding IsDrawing}", (string?)Named("DrawingButtons").Attribute("IsVisible"));
    }

    private static XElement Content(string page) =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Views", page)).Root!.Elements()
            .First(e => !e.Name.LocalName.Contains('.', StringComparison.Ordinal));
}
