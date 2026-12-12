using Erinnerfant.Models.Quiz;
using Erinnerfant.Services.Matching;

namespace Erinnerfant.Services.Quiz;

/// <summary>The latest real answer to one profile-building question, for the admin dashboard (issues #32, #35).</summary>
/// <param name="Question">The answered question.</param>
/// <param name="Answer">The latest real answer as given.</param>
/// <param name="AnsweredAtUtc">When that answer was given, in UTC.</param>
public sealed record ProfileAnswerSummary(ProfileQuestion Question, string Answer, DateTime AnsweredAtUtc);

/// <summary>
/// Picks the collected profile information of the "Durchgerüttelt" for the admin dashboard: per question the latest
/// answer that is real. Empty or whitespace answers and answers that only say "unbekannt" are no real answers, and
/// questions without any real answer are left out.
/// </summary>
public static class ProfileAnswerOverview
{
    private static readonly HashSet<string> UnknownAnswers = new(StringComparer.Ordinal) { "unbekannt", "unknown" };

    /// <summary>Gets a value indicating whether <paramref name="answer"/> is a real answer worth showing.</summary>
    public static bool IsRealAnswer(string? answer)
    {
        if (string.IsNullOrWhiteSpace(answer))
        {
            return false;
        }

        var normalized = TextNormalizer.Normalize(answer);
        return normalized.Length > 0 && !UnknownAnswers.Contains(normalized);
    }

    /// <summary>Gets the latest real answer of every answered question, ordered by category and question.</summary>
    public static IReadOnlyList<ProfileAnswerSummary> Build(IEnumerable<ProfileAnswerRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        return records
            .Where(r => IsRealAnswer(r.Answer))
            .GroupBy(r => r.QuestionId, StringComparer.Ordinal)
            .Select(g => (Record: g.OrderByDescending(r => r.AnsweredAtUtc).First(), Question: ProfileQuestionCatalog.Find(g.Key)))
            .Where(x => x.Question is not null)
            .Select(x => new ProfileAnswerSummary(x.Question!, x.Record.Answer.Trim(), x.Record.AnsweredAtUtc))
            .OrderBy(s => s.Question.Category)
            .ThenBy(s => s.Question.Id, StringComparer.Ordinal)
            .ToList();
    }
}
