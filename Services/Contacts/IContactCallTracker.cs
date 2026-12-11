namespace Erinnerfant.Services.Contacts;

/// <summary>
/// Keeps <see cref="Models.SocialContact.LastCalledAtUtc"/> up to date from the calls of the call log integration.
/// </summary>
public interface IContactCallTracker
{
    /// <summary>
    /// Assigns conversations to contacts by phone number, or by name for calls without a usable number,
    /// and moves their last call forward; older calls never move it back. Calls shorter than the minimum call duration
    /// of the settings do not count as contacted. Never throws.
    /// </summary>
    /// <param name="calls">The conversations; missed or unconnected calls must not be passed.</param>
    /// <returns>The number of contacts whose last call moved forward.</returns>
    Task<int> RecordCallsAsync(IEnumerable<ContactCall> calls);

    /// <summary>
    /// Records the stored calls and the conversations in the recent device call log, e.g. after the
    /// address book sync imported new contacts. Never throws.
    /// </summary>
    /// <param name="cancellationToken">Cancels reading the call log.</param>
    /// <returns>The number of contacts whose last call moved forward.</returns>
    Task<int> RefreshAsync(CancellationToken cancellationToken = default);
}
