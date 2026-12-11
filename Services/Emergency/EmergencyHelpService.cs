using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Default <see cref="IEmergencyHelpService"/>.
/// </summary>
public sealed class EmergencyHelpService : IEmergencyHelpService
{
    private readonly IEmergencyLocationProvider _location;
    private readonly IEmergencyAlertDispatcher _dispatcher;
    private readonly IEmergencySettingsStore _settings;
    private readonly IEmergencyDialer _dialer;
    private readonly IPersonRepository _people;
    private readonly EmergencyOptions _options;
    private readonly ILogger<EmergencyHelpService> _logger;
    private readonly IEmergencySmsSender _sms;

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencyHelpService"/> class.
    /// </summary>
    /// <param name="location">Determines the position.</param>
    /// <param name="dispatcher">Delivers the help request.</param>
    /// <param name="settings">The help button settings.</param>
    /// <param name="dialer">Places the call.</param>
    /// <param name="people">The people, for the senior's name.</param>
    /// <param name="options">The timing.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="sms">Sends the location text message before the call (issue #33).</param>
    public EmergencyHelpService(
        IEmergencyLocationProvider location,
        IEmergencyAlertDispatcher dispatcher,
        IEmergencySettingsStore settings,
        IEmergencyDialer dialer,
        IPersonRepository people,
        EmergencyOptions options,
        ILogger<EmergencyHelpService> logger,
        IEmergencySmsSender sms)
    {
        _sms = sms;
        _location = location;
        _dispatcher = dispatcher;
        _settings = settings;
        _dialer = dialer;
        _people = people;
        _options = options;
        _logger = logger;
    }

    /// <inheritdoc />
    public TimeSpan UndoWindow => _options.UndoWindow;

    /// <inheritdoc />
    public async Task<EmergencyHelpResult> SendHelpAsync()
    {
        var location = await GetLocationAsync().ConfigureAwait(false);
        var message = await CreateMessageAsync().ConfigureAwait(false);
        var dispatch = await _dispatcher.DispatchAsync(location, message).ConfigureAwait(false);
        await TrySendLocationSmsAsync(location, message).ConfigureAwait(false);
        var isCallPlaced = await TryCallAsync().ConfigureAwait(false);
        if (isCallPlaced)
        {
            await _dispatcher.MarkCallPlacedAsync(dispatch.AlertId).ConfigureAwait(false);
        }

        return new EmergencyHelpResult(dispatch, isCallPlaced);
    }

    /// <inheritdoc />
    public Task RetryQueuedAsync() => _dispatcher.RetryQueuedAsync();

    private async Task<EmergencyLocation?> GetLocationAsync()
    {
        try
        {
            return await _location.GetLocationAsync(_options.LocationTimeout).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Position for the help request unavailable");
            return null;
        }
    }

    private async Task<string> CreateMessageAsync()
    {
        try
        {
            var person = await _people.GetPrimaryPersonAsync().ConfigureAwait(false);
            if (person is not null)
            {
                return string.Format(AppResources.EmergencyAlertMessageWithName, person.Name);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Name for the help request unavailable");
        }

        return AppResources.EmergencyAlertMessage;
    }

    /// <summary>
    /// Sends the help message with a Google Maps link to the first emergency contact (issue #33). Every failure only logs a
    /// warning, and the wait is capped by <see cref="EmergencyOptions.SmsTimeout"/>, so the call is never blocked.
    /// </summary>
    private async Task TrySendLocationSmsAsync(EmergencyLocation? location, string message)
    {
        if (!_sms.IsSupported)
        {
            return;
        }

        try
        {
            var settings = await _settings.GetAsync().ConfigureAwait(false);
            var number = settings.EmergencyPhoneNumber;
            if (string.IsNullOrWhiteSpace(number))
            {
                return;
            }

            if (!_sms.HasPermission)
            {
                _logger.LogWarning("Location text message skipped: the permission to send text messages is missing");
                return;
            }

            if (location is null)
            {
                _logger.LogWarning("Location text message sent without a map link: the position is unavailable");
            }

            using var timeout = new CancellationTokenSource(_options.SmsTimeout);
            var send = _sms.SendAsync(number, EmergencySmsText.Create(message, location), timeout.Token);
            var finished = await Task.WhenAny(send, Task.Delay(_options.SmsTimeout)).ConfigureAwait(false);
            if (finished != send)
            {
                _logger.LogWarning("Location text message not confirmed within {Timeout}; calling anyway", _options.SmsTimeout);
                _ = send.ContinueWith(t => _logger.LogWarning(t.Exception, "Location text message failed late"), TaskContinuationOptions.OnlyOnFaulted);
                return;
            }

            var sent = await send.ConfigureAwait(false);
            _logger.Log(sent ? LogLevel.Information : LogLevel.Warning, "Location text message sent: {Sent}", sent);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sending the location text message failed; calling anyway");
        }
    }

    /// <summary>Calls the first emergency contact if the admin switched the automatic call on.</summary>
    private async Task<bool> TryCallAsync()
    {
        EmergencySettings settings;
        try
        {
            settings = await _settings.GetAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the emergency call settings failed");
            return false;
        }

        if (!settings.ShouldAutoCall)
        {
            return false;
        }

        try
        {
            var started = await _dialer.CallAsync(settings.EmergencyPhoneNumber!).ConfigureAwait(false);
            _logger.LogInformation("Emergency call started: {Started}", started);
            return started;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Calling the first emergency contact failed");
            return false;
        }
    }
}
