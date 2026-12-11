using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The illustrations bundled with the app (issues #26, #27): the warm built-in puzzle photos, so the picture puzzle is
/// playable before any own photos exist, the illustrated game tiles and the game backgrounds. They are app package
/// assets below <c>Resources/Raw</c>.
/// </summary>
public static class GameArt
{
    /// <summary>The built-in puzzle photos: a cottage garden, an Alpine lake and a market stand.</summary>
    public static IReadOnlyList<string> BuiltInPuzzlePhotos { get; } =
    [
        "games/puzzle_garden.jpg",
        "games/puzzle_lake.jpg",
        "games/puzzle_market.jpg"
    ];

    /// <summary>The illustrated tile of the picture puzzle in the games menu.</summary>
    public const string ImagePuzzleTile = "games/tile_puzzle.jpg";

    /// <summary>The illustrated tile of the random game in the games menu.</summary>
    public const string SurpriseTile = "games/tile_surprise.jpg";

    /// <summary>The warm casual-game background of the games menu.</summary>
    public const string MenuBackground = "games/bg_games_menu.jpg";

    /// <summary>The wooden workshop table the picture puzzle is played on.</summary>
    public const string WoodTableBackground = "games/bg_wood_table.jpg";

    /// <summary>Gets the built-in puzzle photo for a random number from 0 (inclusive) to 1 (exclusive).</summary>
    public static PuzzlePhoto PickBuiltInPhoto(double random)
    {
        var index = Math.Clamp((int)(random * BuiltInPuzzlePhotos.Count), 0, BuiltInPuzzlePhotos.Count - 1);
        return new PuzzlePhoto(BuiltInPuzzlePhotos[index], PuzzlePhotoKind.BuiltIn);
    }
}
