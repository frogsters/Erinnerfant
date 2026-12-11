using Erinnerfant.Models;

namespace Erinnerfant.Services.Proactive;

/// <summary>A card a producer would like the worker to deliver.</summary>
/// <param name="Card">The card data with a stable source key.</param>
/// <param name="SubjectId">What the card is about, e.g. the contact, for the rotation; or <c>null</c>.</param>
public sealed record ProactiveCandidate(ProactiveCard Card, Guid? SubjectId);
