using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// <see cref="ICallNotificationService"/> for platforms without call detection; never shows anything.
/// </summary>
public sealed class UnsupportedCallNotificationService : ICallNotificationService
{
    /// <inheritdoc />
    public bool CanNotify => false;

    /// <inheritdoc />
    public Task ShowCallNoteRequestAsync(CallRecord call, string callerName) => Task.CompletedTask;

    /// <inheritdoc />
    public void Cancel(Guid callRecordId)
    {
    }
}
