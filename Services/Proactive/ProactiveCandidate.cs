using Erinnerfant.Models;

namespace Erinnerfant.Services.Proactive;

/// <summary>A card a producer would like the worker to deliver.</summary>
/// <param name="Card">The card data with a stable source key.</param>
/// <param name="SubjectId">What the card is about, e.g. the contact, for the rotation; or <c>null</c>.</param>
/// <param name="RenewsExisting">
/// Whether an open card with the same source key is renewed and announced again rather than left alone, so a repeated
/// reminder replaces the earlier one (issue #86).
/// </param>
/// <param name="LedgerKey">
/// The key the delivery is booked under in the ledger, or <c>null</c> for the card's own source key. A producer whose
/// cards have a stable key uses it to keep booking its cooldowns, e.g. the check-in slot of the day.
/// </param>
public sealed record ProactiveCandidate(ProactiveCard Card, Guid? SubjectId, bool RenewsExisting = false, string? LedgerKey = null);
