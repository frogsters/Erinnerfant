namespace Erinnerfant.Services.Phone;

/// <summary>
/// Brings the user back to the active call screen from anywhere in Erinnerfant (issue #134).
/// Works both normally and while the app is pinned, because the call screen runs inside Erinnerfant.
/// </summary>
public interface IInCallNavigator
{
    /// <summary>
    /// Opens the running call screen if a call is active and not ending.
    /// </summary>
    /// <returns><c>true</c> if a call is active and the call screen was requested; otherwise <c>false</c>.</returns>
    bool TryOpenRunningCall();
}

/// <summary>Fallback on platforms without an own call screen.</summary>
public sealed class UnsupportedInCallNavigator : IInCallNavigator
{
    /// <inheritdoc />
    public bool TryOpenRunningCall() => false;
}
