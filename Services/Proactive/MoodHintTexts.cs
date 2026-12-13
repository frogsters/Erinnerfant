using System.Globalization;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Gamification;

namespace Erinnerfant.Services.Proactive;

/// <summary>
/// The short German nudges of the mood hint (issue #90): five per category for a sad and five for a grumpy elephant,
/// each naming the concrete activity, plus the title, icon and target of every category.
/// </summary>
public static class MoodHintTexts
{
    private static readonly Dictionary<(TamagotchiMood Mood, TamagotchiCategory Category), string[]> Variants = new()
    {
        [(TamagotchiMood.Sad, TamagotchiCategory.Games)] =
        [
            AppResources.MoodHintSadGames1, AppResources.MoodHintSadGames2, AppResources.MoodHintSadGames3,
            AppResources.MoodHintSadGames4, AppResources.MoodHintSadGames5
        ],
        [(TamagotchiMood.Angry, TamagotchiCategory.Games)] =
        [
            AppResources.MoodHintAngryGames1, AppResources.MoodHintAngryGames2, AppResources.MoodHintAngryGames3,
            AppResources.MoodHintAngryGames4, AppResources.MoodHintAngryGames5
        ],
        [(TamagotchiMood.Sad, TamagotchiCategory.Calls)] =
        [
            AppResources.MoodHintSadCalls1, AppResources.MoodHintSadCalls2, AppResources.MoodHintSadCalls3,
            AppResources.MoodHintSadCalls4, AppResources.MoodHintSadCalls5
        ],
        [(TamagotchiMood.Angry, TamagotchiCategory.Calls)] =
        [
            AppResources.MoodHintAngryCalls1, AppResources.MoodHintAngryCalls2, AppResources.MoodHintAngryCalls3,
            AppResources.MoodHintAngryCalls4, AppResources.MoodHintAngryCalls5
        ],
        [(TamagotchiMood.Sad, TamagotchiCategory.Places)] =
        [
            AppResources.MoodHintSadPlaces1, AppResources.MoodHintSadPlaces2, AppResources.MoodHintSadPlaces3,
            AppResources.MoodHintSadPlaces4, AppResources.MoodHintSadPlaces5
        ],
        [(TamagotchiMood.Angry, TamagotchiCategory.Places)] =
        [
            AppResources.MoodHintAngryPlaces1, AppResources.MoodHintAngryPlaces2, AppResources.MoodHintAngryPlaces3,
            AppResources.MoodHintAngryPlaces4, AppResources.MoodHintAngryPlaces5
        ],
        [(TamagotchiMood.Sad, TamagotchiCategory.Diary)] =
        [
            AppResources.MoodHintSadDiary1, AppResources.MoodHintSadDiary2, AppResources.MoodHintSadDiary3,
            AppResources.MoodHintSadDiary4, AppResources.MoodHintSadDiary5
        ],
        [(TamagotchiMood.Angry, TamagotchiCategory.Diary)] =
        [
            AppResources.MoodHintAngryDiary1, AppResources.MoodHintAngryDiary2, AppResources.MoodHintAngryDiary3,
            AppResources.MoodHintAngryDiary4, AppResources.MoodHintAngryDiary5
        ]
    };

    /// <summary>Gets the number of text variants for <paramref name="mood"/> and <paramref name="category"/>.</summary>
    public static int CountVariants(TamagotchiMood mood, TamagotchiCategory category) => Variants[(mood, category)].Length;

    /// <summary>
    /// Gets the text of variant <paramref name="variant"/>; for games, <paramref name="gameName"/> fills the placeholder.
    /// </summary>
    public static string GetText(TamagotchiMood mood, TamagotchiCategory category, int variant, string? gameName)
    {
        var variants = Variants[(mood, category)];
        var text = variants[((variant % variants.Length) + variants.Length) % variants.Length];
        return category == TamagotchiCategory.Games
            ? string.Format(CultureInfo.CurrentCulture, text, gameName)
            : text;
    }

    /// <summary>Gets the index of the variant after <paramref name="lastVariant"/>, starting at the first one.</summary>
    public static int NextVariant(int? lastVariant, int count) => lastVariant is { } last ? (last + 1) % count : 0;

    /// <summary>Gets the title of the mood hint.</summary>
    public static string GetTitle(TamagotchiMood mood) =>
        mood == TamagotchiMood.Angry ? AppResources.MoodHintAngryTitle : AppResources.MoodHintSadTitle;

    /// <summary>Gets the icon of a category.</summary>
    public static string GetGlyph(TamagotchiCategory category) => category switch
    {
        TamagotchiCategory.Games => Icons.Games,
        TamagotchiCategory.Calls => Icons.Call,
        TamagotchiCategory.Diary => Icons.Diary,
        _ => Icons.Place
    };
}
