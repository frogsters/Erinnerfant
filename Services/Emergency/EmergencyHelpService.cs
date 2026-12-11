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

    /// <summary>
    /// Initializes a new instance of the <see cref="EmergencyHelpService"/> class.
    /// </summary>
    public EmergencyHelpService(
        IEmergencyLocationProvider location,
        IEmergencyAlertDispatcher dispatcher,
        IEmergencySettingsStore settings,
        IEmergencyDialer dialer,
        IPersonRepository people,
        EmergencyOptions options,
        ILogger<EmergencyHelpService> logger)
    {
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
