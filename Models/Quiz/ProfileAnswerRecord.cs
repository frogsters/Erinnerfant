using SQLite;

namespace Erinnerfant.Models.Quiz;

/// <summary>
/// One answer of the main user to a profile-building question of the "Durchgerüttelt" (issue #35). Guests never write
/// these. Whether a repeated answer agrees with the earlier one feeds the silent profile stability.
/// </summary>
public class ProfileAnswerRecord
{
    /// <summary>Gets or sets the unique identifier.</summary>
    [PrimaryKey]
    public Guid Id { get; set; }

    /// <summary>Gets or sets the question, see <c>ProfileQuestionCatalog</c>.</summary>
    [Indexed]
    public string QuestionId { get; set; } = string.Empty;

    /// <summary>Gets or sets the profile field the question builds, e.g. <c>birthPlace</c>.</summary>
    public string ProfileField { get; set; } = string.Empty;

    /// <summary>Gets or sets the answer as given.</summary>
    public string Answer { get; set; } = string.Empty;

    /// <summary>Gets or sets when the question was answered, in UTC.</summary>
    [Indexed]
    public DateTime AnsweredAtUtc { get; set; }

    /// <summary>
    /// Gets or sets whether the answer agrees with the previous answer to the same question, or <c>null</c> for the first answer.
    /// </summary>
    public bool? IsConsistent { get; set; }
}
