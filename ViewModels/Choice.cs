using Erinnerfant.Models;

namespace Erinnerfant.ViewModels;

/// <summary>
/// One choice offered by a <see cref="ChoiceGroupViewModel"/>.
/// </summary>
/// <param name="Title">Localized caption.</param>
/// <param name="Value">Value reported when the choice is selected.</param>
/// <param name="Glyph">Optional icon glyph from <see cref="Resources.Icons"/>.</param>
/// <param name="ShortTitle">Optional compact caption for tight layouts such as a segmented row; defaults to the title.</param>
/// <param name="Preview">Optional graphical preview shown on a visual selection card (issue #126).</param>
public sealed record Choice(string Title, object Value, string? Glyph = null, string? ShortTitle = null,
    ChoicePreview? Preview = null);
