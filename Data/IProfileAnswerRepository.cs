using Erinnerfant.Models.Quiz;

namespace Erinnerfant.Data;

/// <summary>Stores the main user's profile answers of the "Durchgerüttelt" (issue #35).</summary>
public interface IProfileAnswerRepository
{
    /// <summary>Adds an answer.</summary>
    Task AddAsync(ProfileAnswerRecord record);

    /// <summary>Gets every stored answer, newest first.</summary>
    Task<IReadOnlyList<ProfileAnswerRecord>> GetAllAsync();

    /// <summary>Gets the latest answer to a question, or <c>null</c>.</summary>
    Task<ProfileAnswerRecord?> GetLatestAsync(string questionId);

    /// <summary>Gets when each question was answered last, in UTC.</summary>
    Task<IReadOnlyDictionary<string, DateTime>> GetLastAnsweredAsync();

    /// <summary>Gets how many repeated answers were compared and how many agreed.</summary>
    Task<(int Compared, int Consistent)> GetStabilityCountsAsync();
}
