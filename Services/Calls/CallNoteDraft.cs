using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Everything the call note page needs to know about one call.
/// </summary>
/// <param name="Call">The processed call.</param>
/// <param name="Person">The linked or matched person, or <c>null</c>.</param>
/// <param name="ExistingNote">Title of the note saved before, or <c>null</c> if there is none yet.</param>
public sealed record CallNoteDraft(CallRecord Call, Person? Person, string? ExistingNote);
