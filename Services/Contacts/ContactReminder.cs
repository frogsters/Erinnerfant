namespace Erinnerfant.Services.Contacts;

/// <summary>A gentle suggestion to call a contact again.</summary>
/// <param name="ContactId">The contact's id.</param>
/// <param name="DisplayName">The contact's display name.</param>
/// <param name="Text">The localized, pressure-free reminder text without numbers or intervals.</param>
/// <param name="PhotoUri">URI of the contact photo, or <c>null</c>.</param>
/// <param name="OverdueRatio">How far the contact is past its cadence, e.g. <c>1.5</c>; weights the rotation (issue #22).</param>
public sealed record ContactReminder(Guid ContactId, string DisplayName, string Text, string? PhotoUri = null, double OverdueRatio = 1);
