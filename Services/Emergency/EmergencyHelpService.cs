using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Resources.Strings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Emergency;

/// <summary>
/// Default <see cref="IEmergencyHelpService"/>: the call to the first emergency contact starts right away, while the
/// position is looked up and the request to the admins and the location text message go out in parallel (issue #51).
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
    /// <param name="sms">Sends the location text message in parallel to the call (issues #33 and #51).</param>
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
        var settings = await GetSettingsAsync().ConfigureAwait(false);

        // The call is started first and never waits for the position or the text message.
        var call = TryCallAsync(settings);
        var alert = LocateAndNotifyAsync(settings);
        await Task.WhenAll(call, alert).ConfigureAwait(false);

        var isCallPlaced = await call.ConfigureAwait(false);
        var dispatch = await alert.ConfigureAwait(false);
        if (isCallPlaced && dispatch.AlertId != Guid.Empty)
        {
            await MarkCallPlacedAsync(dispatch.AlertId).ConfigureAwait(false);
        }

        return new EmergencyHelpResult(dispatch, isCallPlaced);
    }

    /// <inheritdoc />
    public Task RetryQueuedAsync() => _dispatcher.RetryQueuedAsync();

    private async Task<EmergencySettings?> GetSettingsAsync()
    {
        try
        {
            return await _settings.GetAsync().ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the emergency settings failed; the help request goes out without call and text message");
            return null;
        }
    }

    /// <summary>Looks up the position, then sends the request to the admins and the location text message at the same time.</summary>
    private async Task<EmergencyDispatchResult> LocateAndNotifyAsync(EmergencySettings? settings)
    {
        var messageTask = CreateMessageAsync();
        var location = await GetLocationAsync().ConfigureAwait(false);
        var message = await messageTask.ConfigureAwait(false);

        var dispatch = DispatchAsync(location, message);
        var sms = TrySendLocationSmsAsync(settings?.EmergencyPhoneNumber, location, message);
        await Task.WhenAll(dispatch, sms).ConfigureAwait(false);
        return await dispatch.ConfigureAwait(false);
    }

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

    private async Task<EmergencyDispatchResult> DispatchAsync(EmergencyLocation? location, string message)
    {
        try
        {
            return await _dispatcher.DispatchAsync(location, message).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Dispatching the help request failed");
            return new EmergencyDispatchResult(EmergencyAlertStatus.Failed, Guid.Empty, 0, location is not null);
        }
    }

    /// <summary>
    /// Sends the help message with a Google Maps link to the first emergency contact (issues #33 and #51). Every failure
    /// only logs a warning; the wait for the confirmation is capped by <see cref="EmergencyOptions.SmsTimeout"/>.
    /// </summary>
    private async Task TrySendLocationSmsAsync(string? number, EmergencyLocation? location, string message)
    {
        if (string.IsNullOrWhiteSpace(number) || !_sms.IsSupported)
        {
            return;
        }

        try
        {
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
                _logger.LogWarning("Location text message not confirmed within {Timeout}", _options.SmsTimeout);
                _ = send.ContinueWith(t => _logger.LogWarning(t.Exception, "Location text message failed late"), TaskContinuationOptions.OnlyOnFaulted);
                return;
            }

            var result = await send.ConfigureAwait(false);
            _logger.Log(
                result.IsHandedOver ? LogLevel.Information : LogLevel.Warning,
                "Location text message: {Status} (error code {ErrorCode})",
                result.Status,
                result.ErrorCode);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Sending the location text message failed");
        }
    }

    /// <summary>Calls the first emergency contact if the admin switched the automatic call on.</summary>
    private async Task<bool> TryCallAsync(EmergencySettings? settings)
    {
        if (settings is not { ShouldAutoCall: true })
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

    private async Task MarkCallPlacedAsync(Guid alertId)
    {
        try
        {
            await _dispatcher.MarkCallPlacedAsync(alertId).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Noting the call on the help request failed");
        }
    }
}
