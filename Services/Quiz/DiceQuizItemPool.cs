using System.Globalization;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>The items of every "Durchgerüttelt" mode (issue #35).</summary>
public static class DiceQuizItemPool
{
    private static readonly DiceQuizItem[] DiceFaces = Enumerable.Range(1, 6).Select(n => Number(DiceQuizMode.Dice, n)).ToArray();
    private static readonly DiceQuizItem[] Digits = Enumerable.Range(0, 10).Select(n => Number(DiceQuizMode.Numbers, n)).ToArray();

    private static readonly DiceQuizItem[] SymbolItems =
    [
        Symbol("elephant", "Elefant", "🐘", "Elefanten"), Symbol("bee", "Biene", "🐝", "Bienen"),
        Symbol("horse", "Pferd", "🐴", "Pferde", "Ross"), Symbol("dog", "Hund", "🐶", "Hunde"),
        Symbol("cat", "Katze", "🐱", "Kater", "Mieze"), Symbol("bird", "Vogel", "🐦", "Vögel", "Vogerl"),
        Symbol("sun", "Sonne", "☀️"), Symbol("flower", "Blume", "🌸", "Blüte"),
        Symbol("tree", "Baum", "🌳", "Bäume"), Symbol("house", "Haus", "🏠", "Häuschen")
    ];

    private static readonly DiceQuizItem[] ColorItems =
    [
        Color("red", "Rot", "#D32F2F"), Color("blue", "Blau", "#1976D2"), Color("green", "Grün", "#388E3C"),
        Color("yellow", "Gelb", "#FBC02D"), Color("orange", "Orange", "#F57C00"), Color("purple", "Lila", "#7B1FA2", "Violett"),
        Color("brown", "Braun", "#6D4C41"), Color("white", "Weiß", "#FAFAFA")
    ];

    private static readonly DiceQuizItem[] WordItems =
        new[] { "Brot", "Wald", "See", "Tisch", "Uhr", "Buch", "Mond", "Stern", "Berg", "Haus", "Garten", "Musik" }
            .Select(w => new DiceQuizItem(DiceQuizMode.Words, w.ToLowerInvariant(), w, []))
            .ToArray();

    // Six unmistakable, clearly distinguishable real animal calls (issue #35).
    private static readonly DiceQuizItem[] SoundItems =
    [
        Sound("rooster", "Hahn", "🐓", "Hähne", "Gockel", "Kikeriki"),
        Sound("dog", "Hund", "🐶", "Hunde", "Wuff", "Wau", "Wauwau"),
        Sound("cat", "Katze", "🐱", "Katzen", "Kater", "Mieze", "Miau"),
        Sound("cow", "Kuh", "🐄", "Kühe", "Muh"),
        Sound("sheep", "Schaf", "🐑", "Schafe", "Mäh"),
        Sound("horse", "Pferd", "🐴", "Pferde", "Ross", "Wiehern", "Hü")
    ];

    /// <summary>Gets all items of a mode.</summary>
    public static IReadOnlyList<DiceQuizItem> For(DiceQuizMode mode) => mode switch
    {
        DiceQuizMode.Dice => DiceFaces,
        DiceQuizMode.Symbols => SymbolItems,
        DiceQuizMode.Colors => ColorItems,
        DiceQuizMode.Numbers => Digits,
        DiceQuizMode.Words => WordItems,
        DiceQuizMode.AnimalSounds => SoundItems,
        _ => throw new ArgumentOutOfRangeException(nameof(mode), mode, "Unknown mode.")
    };

    /// <summary>Gets a value indicating whether items of the mode may repeat, like dice faces or digits.</summary>
    public static bool AllowsRepeats(DiceQuizMode mode) => mode is DiceQuizMode.Dice or DiceQuizMode.Numbers;

    private static DiceQuizItem Number(DiceQuizMode mode, int n)
    {
        var text = n.ToString(CultureInfo.InvariantCulture);
        return new DiceQuizItem(mode, text, text, [NumberWord(n)], Value: n);
    }

    private static string NumberWord(int n) =>
        new[] { "null", "eins", "zwei", "drei", "vier", "fünf", "sechs", "sieben", "acht", "neun" }[n];

    private static DiceQuizItem Symbol(string key, string name, string glyph, params string[] aliases) =>
        new(DiceQuizMode.Symbols, key, name, aliases, Glyph: glyph);

    private static DiceQuizItem Color(string key, string name, string hex, params string[] aliases) =>
        new(DiceQuizMode.Colors, key, name, aliases, ColorHex: hex);

    private static DiceQuizItem Sound(string key, string name, string glyph, params string[] aliases) =>
        new(DiceQuizMode.AnimalSounds, key, name, aliases, Glyph: glyph, SoundAsset: $"games/sounds/{key}.ogg");
}
