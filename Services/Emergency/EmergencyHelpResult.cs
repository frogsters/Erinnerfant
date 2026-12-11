namespace Erinnerfant.Services.Emergency;

/// <summary>Outcome of a help request, including the optional call.</summary>
/// <param name="Dispatch">Outcome of sending the request to the admin contacts.</param>
/// <param name="IsCallPlaced">Whether the first emergency contact was called.</param>
public sealed record EmergencyHelpResult(EmergencyDispatchResult Dispatch, bool IsCallPlaced);
