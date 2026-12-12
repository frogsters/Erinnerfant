using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Photos;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The illustrations bundled with the app (issues #26, #27): the warm built-in puzzle photos, so the picture puzzle is
/// playable before any own photos exist, the illustrated game tiles and the game backgrounds. They are app package
/// assets below <c>Resources/Raw</c>.
/// </summary>
public static class GameArt
{
    /// <summary>
    /// The built-in puzzle photos: the ten placeholder scenes of the photo pool (issue #34), a cottage garden, an
    /// Alpine lake and a market stand first.
    /// </summary>
    public static IReadOnlyList<string> BuiltInPuzzlePhotos => BundledPhotos.PlaceholderPhotos;

    /// <summary>The illustrated tile of the picture puzzle in the games menu.</summary>
    public const string ImagePuzzleTile = "games/tile_puzzle.jpg";

    /// <summary>The illustrated tile of "Finde Hugo" in the games menu.</summary>
    public const string FindHugoTile = "games/tile_find_hugo.jpg";

    /// <summary>The illustrated tile of the "Durchgerüttelt" in the games menu.</summary>
    public const string DiceQuizTile = "games/tile_dice_quiz.jpg";

    /// <summary>The illustrated tile of "Startampel" in the games menu.</summary>
    public const string StroopTile = "games/tile_stroop.jpg";

    /// <summary>The illustrated tile of "Klangfolge" in the games menu.</summary>
    public const string SimonSaysTile = "games/tile_simon_says.jpg";

    /// <summary>The illustrated tile of "Blitzschnell" in the games menu.</summary>
    public const string ReactionTestTile = "games/tile_reaction_test.jpg";

    /// <summary>The illustrated tile of "Malstunde" in the games menu.</summary>
    public const string DrawingTile = "games/tile_drawing.jpg";

    /// <summary>The illustrated tile of the random game in the games menu.</summary>
    public const string SurpriseTile = "games/tile_surprise.jpg";

    /// <summary>The warm casual-game background of the games menu.</summary>
    public const string MenuBackground = "games/bg_games_menu.jpg";

    /// <summary>The wooden workshop table the picture puzzle is played on.</summary>
    public const string WoodTableBackground = "games/bg_wood_table.jpg";

    /// <summary>The Formula 1 racetrack at the start line that "Startampel" is played on.</summary>
    public const string RacetrackBackground = "games/bg_racetrack.jpg";

    /// <summary>The calm music garden that "Klangfolge" is played in.</summary>
    public const string MusicGardenBackground = "games/bg_music_garden.jpg";

    /// <summary>Gets the tone clip of a "Klangfolge" pad: C4, E4, G4 and C5, a calm major chord from low to high.</summary>
    /// <param name="pad">The pad.</param>
    public static string SimonSaysTone(SimonPad pad) => pad switch
    {
        SimonPad.Red => "games/sounds/simon_c4.ogg",
        SimonPad.Blue => "games/sounds/simon_e4.ogg",
        SimonPad.Yellow => "games/sounds/simon_g4.ogg",
        SimonPad.Green => "games/sounds/simon_c5.ogg",
        _ => throw new ArgumentOutOfRangeException(nameof(pad), pad, "Unknown pad.")
    };

    /// <summary>The calm summer meadow with ladybugs that "Blitzschnell" is played on.</summary>
    public const string MeadowBackground = "games/bg_meadow.jpg";

    /// <summary>The gentle tone played with the red field of "Blitzschnell".</summary>
    public const string ReactionGoTone = "games/sounds/reaction_go.ogg";

    /// <summary>The calm painting studio that "Malstunde" is played in.</summary>
    public const string DrawingStudioBackground = "games/bg_drawing_studio.jpg";

    /// <summary>Gets the built-in puzzle photo for a random number from 0 (inclusive) to 1 (exclusive).</summary>
    public static PuzzlePhoto PickBuiltInPhoto(double random)
    {
        var index = Math.Clamp((int)(random * BuiltInPuzzlePhotos.Count), 0, BuiltInPuzzlePhotos.Count - 1);
        return new PuzzlePhoto(BuiltInPuzzlePhotos[index], PuzzlePhotoKind.BuiltIn);
    }
}
