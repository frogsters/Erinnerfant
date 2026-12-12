namespace Erinnerfant.Services.Diary;

/// <summary>
/// The morning routine of issue #49: the review of yesterday and the last week, and the completion of the day after the
/// recall quiz.
/// </summary>
public interface IMorningRoutineService
{
    /// <summary>Gets the current local day.</summary>
    DateOnly Today { get; }

    /// <summary>Builds today's review; never throws for unreadable diary sources.</summary>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task<MorningRoutineReview> GetReviewAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets a value indicating whether the morning routine of <paramref name="day"/> was completed.</summary>
    bool IsCompleted(DateOnly day);

    /// <summary>Marks the morning routine of <paramref name="day"/> completed and completes its morning card.</summary>
    /// <param name="day">The local day.</param>
    /// <param name="cancellationToken">Cancels the operation.</param>
    Task MarkCompletedAsync(DateOnly day, CancellationToken cancellationToken = default);
}
