namespace Erinnerfant.ViewModels;

/// <summary>
/// One choice offered by a <see cref="ChoiceGroupViewModel"/>.
/// </summary>
/// <param name="Title">Localized caption.</param>
/// <param name="Value">Value reported when the choice is selected.</param>
/// <param name="Glyph">Optional icon glyph from <see cref="Resources.Icons"/>.</param>
public sealed record Choice(string Title, object Value, string? Glyph = null);
