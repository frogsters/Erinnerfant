namespace Erinnerfant.Services.Diary;

/// <summary>Persists the last day the morning routine was completed (issue #49), so the morning card is not offered again.</summary>
public interface IMorningRoutineStateStore
{
    /// <summary>Gets or sets the last local day the morning routine was completed, or <c>null</c>.</summary>
    DateOnly? LastCompletedDay { get; set; }
}
