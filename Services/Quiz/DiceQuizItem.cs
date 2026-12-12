using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Matching;

namespace Erinnerfant.Services.Quiz;

/// <summary>One remembered item of the "Durchgerüttelt" (issue #35).</summary>
/// <param name="Mode">The stimulus mode.</param>
/// <param name="Key">The stable key, e.g. <c>elephant</c> or <c>3</c>.</param>
/// <param name="Name">The German name shown and spoken, e.g. "Elefant" or "3".</param>
/// <param name="Aliases">Further accepted answers, e.g. "drei".</param>
/// <param name="Glyph">The picture of a symbol, or <c>null</c>.</param>
/// <param name="ColorHex">The color of a swatch, or <c>null</c>.</param>
/// <param name="Value">The number of a die or digit, or 0.</param>
/// <param name="SoundAsset">The sound clip of the audio mode, or <c>null</c>.</param>
public sealed record DiceQuizItem(
    DiceQuizMode Mode,
    string Key,
    string Name,
    IReadOnlyList<string> Aliases,
    string? Glyph = null,
    string? ColorHex = null,
    int Value = 0,
    string? SoundAsset = null)
{
    /// <summary>Gets the answer key of the item.</summary>
    public AnswerKey ToAnswerKey() => new([Name, .. Aliases]);
}
