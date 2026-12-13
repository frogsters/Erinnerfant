using System.Globalization;
using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Services.Quiz;

/// <summary>
/// The player chosen on the "Wer spielt?" screen (issue #26), shown in the player bar of every game.
/// </summary>
/// <param name="Kind">Whether the main user or a guest plays; only the main user is scored.</param>
/// <param name="DisplayName">The name shown in the player bar.</param>
/// <param name="PhotoPath">The path of the player's photo, or <c>null</c> to show the initials.</param>
public sealed record ActivePlayer(PlayerKind Kind, string DisplayName, string? PhotoPath)
{
    /// <summary>
    /// Gets the age in years (issue #85): from the year of birth for the main user, as asked for a guest; <c>null</c>
    /// when unknown.
    /// </summary>
    public int? AgeYears { get; init; }

    /// <summary>Gets a value indicating whether the main user plays.</summary>
    public bool IsMainUser => Kind == PlayerKind.MainUser;

    /// <summary>Gets a value indicating whether a photo is shown.</summary>
    public bool HasPhoto => !string.IsNullOrWhiteSpace(PhotoPath);

    /// <summary>Gets up to two upper-case initials of the name, shown without a photo.</summary>
    public string Initials
    {
        get
        {
            var words = DisplayName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(w => char.IsLetterOrDigit(w[0]))
                .ToArray();
            return words.Length switch
            {
                0 => string.Empty,
                1 => char.ToUpper(words[0][0], CultureInfo.CurrentCulture).ToString(),
                _ => string.Concat(char.ToUpper(words[0][0], CultureInfo.CurrentCulture), char.ToUpper(words[^1][0], CultureInfo.CurrentCulture))
            };
        }
    }
}
