using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Picks the name a call is shown and saved with.
/// </summary>
public static class CallerNames
{
    /// <summary>
    /// Gets the first non-empty of the person's name, the call log contact name and the phone number,
    /// or the localized "unknown number" text.
    /// </summary>
    public static string Resolve(string? personName, string? contactName, string? phoneNumber) =>
        new[] { personName, contactName, phoneNumber }
            .Select(name => name?.Trim())
            .FirstOrDefault(name => !string.IsNullOrEmpty(name))
        ?? AppResources.CallUnknownCaller;
}
