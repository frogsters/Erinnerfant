using Erinnerfant.Services.Kiosk;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Links.Maui;

/// <summary>
/// <see cref="IEmailLauncher"/> backed by MAUI <see cref="ILauncher"/> with a <c>mailto:</c> URI (issue #129).
/// </summary>
public sealed class MauiEmailLauncher : IEmailLauncher
{
    private readonly ILauncher _launcher;
    private readonly IKioskService _kiosk;
    private readonly ILogger<MauiEmailLauncher> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="MauiEmailLauncher"/> class.
    /// </summary>
    public MauiEmailLauncher(ILauncher launcher, IKioskService kiosk, ILogger<MauiEmailLauncher> logger)
    {
        _launcher = launcher;
        _kiosk = kiosk;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<bool> ComposeAsync(string recipient, string subject, string? body = null)
    {
        if (string.IsNullOrWhiteSpace(recipient))
        {
            return false;
        }

        try
        {
            _kiosk.PrepareForExternalApp();
            var query = $"subject={Uri.EscapeDataString(subject ?? string.Empty)}";
            if (!string.IsNullOrWhiteSpace(body))
            {
                query += $"&body={Uri.EscapeDataString(body)}";
            }

            var uri = new Uri($"mailto:{recipient.Trim()}?{query}");
            var opened = await _launcher.TryOpenAsync(uri);
            if (!opened)
            {
                _logger.LogWarning("No mail app handled feedback URI for {Recipient}", recipient);
            }

            return opened;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Opening mail composer for {Recipient} failed", recipient);
            return false;
        }
    }
}
