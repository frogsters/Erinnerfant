namespace Erinnerfant.Models.Quiz;

/// <summary>Parses the <c>PREFIX-0000</c> identifiers of the question catalog (issue #44).</summary>
public static class QuestionId
{
    /// <summary>The highest number within one prefix.</summary>
    public const int MaxNumber = 999;

    /// <summary>Splits an identifier into its two-letter prefix and number.</summary>
    /// <param name="id">The identifier.</param>
    /// <param name="prefix">The prefix, e.g. <c>AW</c>.</param>
    /// <param name="number">The number, 1 to <see cref="MaxNumber"/>.</param>
    /// <returns><c>true</c> when the identifier is well-formed.</returns>
    public static bool TryParse(string? id, out string prefix, out int number)
    {
        prefix = string.Empty;
        number = 0;
        if (id is not { Length: 7 } || id[2] != '-' || !char.IsAsciiLetterUpper(id[0]) || !char.IsAsciiLetterUpper(id[1]))
        {
            return false;
        }

        if (!int.TryParse(id.AsSpan(3), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out number)
            || number < 1 || number > MaxNumber)
        {
            return false;
        }

        prefix = id[..2];
        return true;
    }
}
