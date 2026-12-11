using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// A note on a call entered by hand, e.g. on iOS or without call log permission.
/// </summary>
/// <param name="PersonId">The person the call was with, or <c>null</c> for someone else.</param>
/// <param name="ContactName">Who the call was with if it was no known person, e.g. "Arztpraxis"; optional.</param>
/// <param name="Direction">Who called whom.</param>
/// <param name="Note">What the call was about.</param>
public sealed record ManualCallNote(Guid? PersonId, string? ContactName, CallDirection Direction, string Note);
