using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Services.Contacts;
using Erinnerfant.Services.Features;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Default <see cref="ICallTracker"/>: a small state machine over the persisted <see cref="CallSession"/>.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Ringing → off hook → idle is an answered incoming call; its duration runs from off hook to idle.</item>
/// <item>Ringing → idle is a missed call.</item>
/// <item>Off hook → idle without ringing is an outgoing call. Android does not report when the other side answers, so its
/// duration includes the ringing tone; calls shorter than <see cref="MinimumOutgoingSeconds"/> count as not connected.</item>
/// <item>The screening service and the in-app dialer may both report the same outgoing call; reports with the same number
/// are merged into one session, so a call is never recorded twice.</item>
/// <item>A call nobody identified (no screening role, not dialed in the app) is dropped.</item>
/// <item>Every missed call, identified or not, and every outgoing call also go to the missed-call hint of the start page
/// (<see cref="IMissedCallNoticeService"/>, issue #116), which needs no number.</item>
/// </list>
/// The finished call is added to the history and <see cref="ICallLogService.CheckForNewCallAsync"/> runs at once.
/// </remarks>
public sealed class CallTracker : ICallTracker
{
    /// <summary>Outgoing calls shorter than this, ringing included, count as not connected.</summary>
    public const int MinimumOutgoingSeconds = 20;

    /// <summary>Number of finished calls kept in the history.</summary>
    public const int HistoryCapacity = 200;

    /// <summary>A report of who a call is with expires if the phone state does not follow within this time.</summary>
    public static readonly TimeSpan IdentityWindow = TimeSpan.FromMinutes(2);

    /// <summary>A session older than this is stale, e.g. because the idle broadcast was lost.</summary>
    public static readonly TimeSpan MaximumCallLength = TimeSpan.FromHours(6);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly ICallTrackingStore _store;
    private readonly ICallLogService _callLog;
    private readonly IContactRepository _contacts;
    private readonly IFeatureFlagService _features;
    private readonly IMissedCallNoticeService _missedCalls;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CallTracker> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallTracker"/> class.
    /// </summary>
    public CallTracker(
        ICallTrackingStore store,
        ICallLogService callLog,
        IContactRepository contacts,
        IFeatureFlagService features,
        IMissedCallNoticeService missedCalls,
        TimeProvider timeProvider,
        ILogger<CallTracker> logger)
    {
        _store = store;
        _callLog = callLog;
        _contacts = contacts;
        _features = features;
        _missedCalls = missedCalls;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    private DateTime UtcNow => _timeProvider.GetUtcNow().UtcDateTime;

    /// <inheritdoc />
    public Task OnCallScreenedAsync(string? phoneNumber, CallDirection direction) =>
        RunAsync("screened call", () => Identify(phoneNumber, direction, startedInApp: false));

    /// <inheritdoc />
    public Task OnInAppCallStartedAsync(string phoneNumber) =>
        RunAsync("in-app call", () => Identify(phoneNumber, CallDirection.Outgoing, startedInApp: true));

    /// <inheritdoc />
    public Task OnCallStateChangedAsync(CallState state) =>
        RunAsync("phone state", () => state switch
        {
            CallState.Ringing => Ring(),
            CallState.OffHook => PickUp(),
            _ => HangUp()
        });

    private async Task RunAsync(string kind, Func<CallLogEntry?> step)
    {
        CallLogEntry? finished = null;
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            await _features.InitializeAsync().ConfigureAwait(false);
            if (!_features.IsEnabled(FeatureNames.CallLog))
            {
                _store.SaveSession(null);
                return;
            }

            finished = step();
            if (finished is not null)
            {
                await AddToHistoryAsync(finished).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            // Call detection runs in broadcast receivers and services: it must never crash the process.
            _logger.LogError(ex, "Handling the {Kind} failed", kind);
            return;
        }
        finally
        {
            _gate.Release();
        }

        if (finished is not null)
        {
            try
            {
                var result = await _callLog.CheckForNewCallAsync().ConfigureAwait(false);
                _logger.LogDebug("Call check after a finished call: {Status}", result.Status);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Checking the finished call failed");
            }
        }
    }

    private CallLogEntry? Identify(string? phoneNumber, CallDirection direction, bool startedInApp)
    {
        var number = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();
        var now = UtcNow;
        var session = LoadCurrentSession(now);
        if (session is null || (session.PhoneNumber is not null && !SameNumber(session.PhoneNumber, number) && !session.HasStarted))
        {
            // No call yet, or an older report that was never followed by a call.
            session = new CallSession { StartedAtUtc = now };
        }
        else if (session.PhoneNumber is not null && !SameNumber(session.PhoneNumber, number))
        {
            _logger.LogDebug("A second call during a running call is not tracked");
            return null;
        }

        session.PhoneNumber ??= number;
        session.StartedInApp |= startedInApp;
        if (session.Direction == CallDirection.Unknown || session.RingingAtUtc is null)
        {
            session.Direction = session.RingingAtUtc is not null ? CallDirection.Incoming : direction;
        }

        _store.SaveSession(session);
        return null;
    }

    private CallLogEntry? Ring()
    {
        var now = UtcNow;
        var session = LoadCurrentSession(now);
        if (session is { RingingAtUtc: not null } or { OffHookAtUtc: not null })
        {
            // Repeated broadcast, or a second call waiting during a running call, which is not tracked.
            return null;
        }

        if (session is null || session.Direction == CallDirection.Outgoing)
        {
            // An incoming call replaces an in-app call that was never dialed.
            session = new CallSession { StartedAtUtc = now };
        }

        session.RingingAtUtc = now;
        session.Direction = CallDirection.Incoming;
        _store.SaveSession(session);
        return null;
    }

    private CallLogEntry? PickUp()
    {
        var now = UtcNow;
        var session = LoadCurrentSession(now) ?? new CallSession { StartedAtUtc = now };
        if (session.OffHookAtUtc is not null)
        {
            // Repeated broadcast of the same state.
            return null;
        }

        session.OffHookAtUtc = now;
        if (session.RingingAtUtc is null)
        {
            session.Direction = CallDirection.Outgoing;
            _missedCalls.RecordOutgoingCall();
        }

        _store.SaveSession(session);
        return null;
    }

    private CallLogEntry? HangUp()
    {
        var now = UtcNow;
        var session = LoadCurrentSession(now);
        if (session is null || !session.HasStarted)
        {
            // Idle without a call, e.g. the first broadcast after the app was installed.
            return null;
        }

        _store.SaveSession(null);
        if (session is { RingingAtUtc: { } rangAt, OffHookAtUtc: null })
        {
            _missedCalls.RecordMissedCall(rangAt);
        }

        if (session.PhoneNumber is null)
        {
            _logger.LogDebug("A call nobody identified ended; it is not recorded");
            return null;
        }

        return ToEntry(session, now);
    }

    private CallSession? LoadCurrentSession(DateTime now)
    {
        var session = _store.LoadSession();
        if (session is null)
        {
            return null;
        }

        var expired = now - session.StartedAtUtc > MaximumCallLength
            || (!session.HasStarted && now - session.StartedAtUtc > IdentityWindow);
        if (expired)
        {
            _store.SaveSession(null);
            return null;
        }

        return session;
    }

    /// <summary>Builds the finished call of a session that went idle at <paramref name="endedAtUtc"/>.</summary>
    public static CallLogEntry ToEntry(CallSession session, DateTime endedAtUtc)
    {
        ArgumentNullException.ThrowIfNull(session);
        var startedAtUtc = new[] { session.StartedAtUtc, session.RingingAtUtc ?? DateTime.MaxValue, session.OffHookAtUtc ?? DateTime.MaxValue }.Min();
        var talkSeconds = session.OffHookAtUtc is { } offHook
            ? (int)Math.Clamp(Math.Round((endedAtUtc - offHook).TotalSeconds), 0, int.MaxValue)
            : 0;

        CallDirection direction;
        int duration;
        if (session.RingingAtUtc is not null)
        {
            direction = session.OffHookAtUtc is null ? CallDirection.Missed : CallDirection.Incoming;
            duration = talkSeconds;
        }
        else
        {
            direction = CallDirection.Outgoing;
            duration = talkSeconds >= MinimumOutgoingSeconds ? talkSeconds : 0;
        }

        return new CallLogEntry
        {
            ExternalCallId = string.Create(CultureInfo.InvariantCulture, $"tracked:{startedAtUtc.Ticks}"),
            PhoneNumber = session.PhoneNumber,
            Direction = direction,
            DurationSeconds = duration,
            TimestampUtc = startedAtUtc
        };
    }

    private async Task AddToHistoryAsync(CallLogEntry call)
    {
        var named = call with { ContactName = await FindContactNameAsync(call.PhoneNumber).ConfigureAwait(false) };
        var history = _store.LoadHistory()
            .Where(c => !string.Equals(c.ExternalCallId, named.ExternalCallId, StringComparison.Ordinal))
            .Append(named)
            .OrderByDescending(c => c.TimestampUtc)
            .Take(HistoryCapacity)
            .ToList();
        _store.SaveHistory(history);
        _logger.LogInformation("Call {CallId} detected: {Direction}, {Seconds} s", named.ExternalCallId, named.Direction, named.DurationSeconds);
    }

    private async Task<string?> FindContactNameAsync(string? phoneNumber)
    {
        if (PhoneNumberMatcher.GetMatchKey(phoneNumber) is not { } key)
        {
            return null;
        }

        try
        {
            var numbers = await _contacts.FindPhoneNumbersAsync([key]).ConfigureAwait(false);
            foreach (var contactId in numbers.Select(n => n.ContactId).Distinct())
            {
                if (await _contacts.GetContactAsync(contactId).ConfigureAwait(false) is { } contact
                    && !string.IsNullOrWhiteSpace(contact.DisplayName))
                {
                    return contact.DisplayName;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Looking up the contact of a detected call failed");
        }

        return null;
    }

    private static bool SameNumber(string? first, string? second)
    {
        if (second is null)
        {
            // A withheld number in a second report still belongs to the running call.
            return true;
        }

        var a = PhoneNumberMatcher.GetMatchKey(first);
        return a is not null && string.Equals(a, PhoneNumberMatcher.GetMatchKey(second), StringComparison.Ordinal);
    }
}
