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

    /// <summary>The illustrated tile of the random game in the games menu.</summary>
    public const string SurpriseTile = "games/tile_surprise.jpg";

    /// <summary>The warm casual-game background of the games menu.</summary>
    public const string MenuBackground = "games/bg_games_menu.jpg";

    /// <summary>The wooden workshop table the picture puzzle is played on.</summary>
    public const string WoodTableBackground = "games/bg_wood_table.jpg";

    /// <summary>The Formula 1 racetrack at the start line that "Startampel" is played on.</summary>
    public const string RacetrackBackground = "games/bg_racetrack.jpg";

    /// <summary>Gets the built-in puzzle photo for a random number from 0 (inclusive) to 1 (exclusive).</summary>
    public static PuzzlePhoto PickBuiltInPhoto(double random)
    {
        var index = Math.Clamp((int)(random * BuiltInPuzzlePhotos.Count), 0, BuiltInPuzzlePhotos.Count - 1);
        return new PuzzlePhoto(BuiltInPuzzlePhotos[index], PuzzlePhotoKind.BuiltIn);
    }
}
