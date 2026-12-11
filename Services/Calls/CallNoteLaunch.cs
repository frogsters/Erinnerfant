namespace Erinnerfant.Services.Calls;

/// <summary>
/// Contract between the "Worum ging es?" notification and the app it launches.
/// </summary>
public static class CallNoteLaunch
{
    /// <summary>Intent action of the notification and its action button.</summary>
    public const string Action = "at.erinnerfant.app.action.CALL_NOTE";

    /// <summary>Intent extra carrying the <see cref="Models.CallRecord.Id"/> as string.</summary>
    public const string CallRecordIdExtra = "at.erinnerfant.app.extra.CALL_RECORD_ID";

    /// <summary>Gets the call to open from the launch <paramref name="action"/> and its <paramref name="callRecordId"/> extra.</summary>
    /// <returns><c>true</c> if the app was launched to take a note on a call.</returns>
    public static bool TryParse(string? action, string? callRecordId, out Guid id)
    {
        id = Guid.Empty;
        return string.Equals(action, Action, StringComparison.Ordinal)
            && Guid.TryParse(callRecordId, out id)
            && id != Guid.Empty;
    }
}
