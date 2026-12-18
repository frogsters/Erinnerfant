namespace Erinnerfant.Services.Links;

/// <summary>
/// Opens the device's mail app with a pre-addressed message, e.g. for caregiver feedback in setup (issue #129).
/// </summary>
public interface IEmailLauncher
{
    /// <summary>Opens a mail composer addressed to <paramref name="recipient"/>.</summary>
    /// <returns><see langword="true"/> if a mail app handled the request; never throws.</returns>
    Task<bool> ComposeAsync(string recipient, string subject, string? body = null);
}
