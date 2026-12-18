using System.Globalization;
using Android;
using Android.Content;
using Android.Content.PM;
using Android.Provider;
using AndroidX.Core.Content;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Erinnerfant.Services.Phone;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Android <see cref="ICallLogSource"/> backed by <see cref="CallLog.Calls"/> (issue #132).
/// Every access checks <see cref="IDefaultDialerService.IsDefaultDialer"/> (<c>RoleManager.IsRoleHeld(ROLE_DIALER)</c>)
/// and <c>READ_CALL_LOG</c> before querying the content provider, as required by Google Play policy.
/// </summary>
public sealed class AndroidCallLogSource : ICallLogSource
{
    /// <summary>Prefix of external call ids read from Android's device call log.</summary>
    public const string ExternalIdPrefix = "calllog:";

    private static readonly string[] Projection =
    [
        CallLog.Calls.InterfaceConsts.Id,
        CallLog.Calls.Number,
        CallLog.Calls.CachedName,
        CallLog.Calls.Duration,
        CallLog.Calls.Type,
        CallLog.Calls.Date,
    ];

    private readonly IDefaultDialerService _dialer;
    private readonly ILogger<AndroidCallLogSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCallLogSource"/> class.
    /// </summary>
    public AndroidCallLogSource(IDefaultDialerService dialer, ILogger<AndroidCallLogSource> logger)
    {
        _dialer = dialer;
        _logger = logger;
    }

    private static Context AppContext => AndroidApplication.Context;

    /// <inheritdoc />
    public bool IsSupported => _dialer.IsSupported;

    /// <inheritdoc />
    public bool IsPermissionGranted =>
        ContextCompat.CheckSelfPermission(AppContext, Manifest.Permission.ReadCallLog) == Permission.Granted;

    /// <inheritdoc />
    public bool HasAccess => _dialer.IsDefaultDialer && IsPermissionGranted;

    /// <inheritdoc />
    public async Task<bool> RequestPermissionAsync()
    {
        // Google Play policy: never ask for READ_CALL_LOG unless Erinnerfant currently holds ROLE_DIALER (issue #148).
        if (!_dialer.IsDefaultDialer)
        {
            _logger.LogInformation("Call log permission not requested: Erinnerfant is not the default phone app");
            return false;
        }

        if (IsPermissionGranted)
        {
            return true;
        }

        try
        {
            ExternalSystemUi.Begin();
            var status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<ReadCallLogPermission>);
            _logger.LogInformation("Call log permission: {Status}", status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Requesting the call log permission failed");
        }

        return IsPermissionGranted;
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CallLogEntry>> ReadRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);

        // Google Play policy: never read CallLog.Calls unless Erinnerfant currently holds ROLE_DIALER.
        if (!_dialer.IsDefaultDialer || !IsPermissionGranted)
        {
            return Task.FromResult<IReadOnlyList<CallLogEntry>>(Array.Empty<CallLogEntry>());
        }

        return Task.Run<IReadOnlyList<CallLogEntry>>(() => QueryCallLog(maxCount, cancellationToken), cancellationToken);
    }

    private IReadOnlyList<CallLogEntry> QueryCallLog(int maxCount, CancellationToken cancellationToken)
    {
        if (!_dialer.IsDefaultDialer || !IsPermissionGranted)
        {
            return Array.Empty<CallLogEntry>();
        }

        try
        {
            var uri = CallLog.Calls.ContentUri;
            if (uri is null || AppContext.ContentResolver is not { } resolver)
            {
                return Array.Empty<CallLogEntry>();
            }

            using var cursor = resolver.Query(uri, Projection, null, null, $"{CallLog.Calls.Date} DESC");
            if (cursor is null)
            {
                return Array.Empty<CallLogEntry>();
            }

            var idCol = cursor.GetColumnIndex(CallLog.Calls.InterfaceConsts.Id);
            var numberCol = cursor.GetColumnIndex(CallLog.Calls.Number);
            var nameCol = cursor.GetColumnIndex(CallLog.Calls.CachedName);
            var durationCol = cursor.GetColumnIndex(CallLog.Calls.Duration);
            var typeCol = cursor.GetColumnIndex(CallLog.Calls.Type);
            var dateCol = cursor.GetColumnIndex(CallLog.Calls.Date);
            // Optional columns (issue #155): the missed reason exists from API 31 on; a missing column reads as "not silenced".
            var missedReasonCol = OperatingSystem.IsAndroidVersionAtLeast(31)
                ? cursor.GetColumnIndex(CallLog.Calls.MissedReason)
                : -1;

            var entries = new List<CallLogEntry>();
            while (entries.Count < maxCount && cursor.MoveToNext())
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                var id = idCol >= 0 ? cursor.GetLong(idCol) : 0L;
                var dateMs = dateCol >= 0 ? cursor.GetLong(dateCol) : 0L;
                if (dateMs <= 0)
                {
                    continue;
                }

                var number = numberCol >= 0 ? cursor.GetString(numberCol)?.Trim() : null;
                var cachedName = nameCol >= 0 ? cursor.GetString(nameCol)?.Trim() : null;
                var duration = durationCol >= 0 ? Math.Max(0, cursor.GetInt(durationCol)) : 0;
                var callType = typeCol >= 0 ? (CallType)cursor.GetInt(typeCol) : (CallType)0;

                entries.Add(new CallLogEntry
                {
                    ExternalCallId = string.Create(CultureInfo.InvariantCulture, $"{ExternalIdPrefix}{id}"),
                    PhoneNumber = string.IsNullOrWhiteSpace(number) ? null : number,
                    ContactName = string.IsNullOrWhiteSpace(cachedName) ? null : cachedName,
                    DurationSeconds = duration,
                    Direction = AndroidCallLogTypes.ToDirection((int)callType),
                    IsScreeningSilenced = missedReasonCol >= 0
                        && !cursor.IsNull(missedReasonCol)
                        && AndroidCallLogTypes.IsScreeningSilenced(cursor.GetLong(missedReasonCol)),
                    TimestampUtc = DateTimeOffset.FromUnixTimeMilliseconds(dateMs).UtcDateTime,
                });
            }

            return entries;
        }
        catch (Java.Lang.SecurityException ex)
        {
            _logger.LogWarning(ex, "Reading the device call log was refused by Android");
            return Array.Empty<CallLogEntry>();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the device call log failed");
            return Array.Empty<CallLogEntry>();
        }
    }

    private sealed class ReadCallLogPermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            [(Manifest.Permission.ReadCallLog, true)];
    }
}
