namespace Erinnerfant.Services.Proactive;

/// <summary>Why a run of the periodic worker ended the way it did.</summary>
public enum ProactiveRunOutcome
{
    /// <summary>The producers were asked; <see cref="ProactiveRunResult.DeliveredCount"/> cards were delivered.</summary>
    Completed,

    /// <summary>Nothing was delivered: it is quiet time.</summary>
    QuietHours,

    /// <summary>Nothing was delivered: the hourly or daily budget is used up.</summary>
    BudgetExhausted,

    /// <summary>Another run was in progress.</summary>
    AlreadyRunning,

    /// <summary>The run failed; the error was logged.</summary>
    Failed
}
