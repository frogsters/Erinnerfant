using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// A completed call from the device call log, shown in the list of recent calls.
/// </summary>
/// <param name="Entry">The call log entry.</param>
/// <param name="Person">The person the call was with, or <c>null</c> if no known person matches.</param>
/// <param name="HasNote">Whether a note on the call has been saved already.</param>
public sealed record RecentCall(CallLogEntry Entry, Person? Person, bool HasNote);
