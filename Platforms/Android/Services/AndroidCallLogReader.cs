using Android;
using Android.Content.PM;
using Android.Provider;
using AndroidX.Core.Content;
using Erinnerfant.Models;
using Erinnerfant.Services.Calls;
using Microsoft.Extensions.Logging;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Reads the Android call log through <see cref="CallLog.Calls"/>; requires <c>READ_CALL_LOG</c>.
/// </summary>
public sealed class AndroidCallLogReader : ICallLogReader
{
    private const string IdColumn = "_id";

    // Values of CallLog.Calls.TYPE; constants instead of CallType, whose newer members need a higher API level.
    private const int IncomingType = 1;
    private const int OutgoingType = 2;
    private const int MissedType = 3;
    private const int RejectedType = 5;
    private const int BlockedType = 6;
    private const int AnsweredExternallyType = 7;

    private static readonly string[] Projection =
    {
        IdColumn,
        CallLog.Calls.Number,
        CallLog.Calls.CachedName,
        CallLog.Calls.Duration,
        CallLog.Calls.Type,
        CallLog.Calls.Date
    };

    private readonly ILogger<AndroidCallLogReader> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidCallLogReader"/> class.
    /// </summary>
    public AndroidCallLogReader(ILogger<AndroidCallLogReader> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public bool IsSupported => true;

    /// <inheritdoc />
    public bool HasAccess =>
        ContextCompat.CheckSelfPermission(AndroidApplication.Context, Manifest.Permission.ReadCallLog) == Permission.Granted;

    /// <inheritdoc />
    public Task<IReadOnlyList<CallLogEntry>> GetRecentCallsAsync(int maxCount, CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxCount);
        if (!HasAccess)
        {
            return Task.FromResult<IReadOnlyList<CallLogEntry>>(Array.Empty<CallLogEntry>());
        }

        return Task.Run(() => Query(maxCount, cancellationToken), cancellationToken);
    }

    private IReadOnlyList<CallLogEntry> Query(int maxCount, CancellationToken cancellationToken)
    {
        var entries = new List<CallLogEntry>(maxCount);
        try
        {
            // No LIMIT in the sort order, newer Android versions reject it; the cursor is read lazily instead.
            using var cursor = AndroidApplication.Context.ContentResolver?.Query(
                CallLog.Calls.ContentUri!,
                Projection,
                selection: null,
                selectionArgs: null,
                sortOrder: $"{CallLog.Calls.Date} DESC");

            while (cursor is not null && entries.Count < maxCount && cursor.MoveToNext())
            {
                cancellationToken.ThrowIfCancellationRequested();
                entries.Add(new CallLogEntry
                {
                    ExternalCallId = cursor.GetLong(0).ToString(System.Globalization.CultureInfo.InvariantCulture),
                    PhoneNumber = cursor.IsNull(1) ? null : cursor.GetString(1),
                    ContactName = cursor.IsNull(2) ? null : cursor.GetString(2),
                    DurationSeconds = (int)Math.Clamp(cursor.GetLong(3), 0, int.MaxValue),
                    Direction = ToDirection(cursor.GetInt(4)),
                    TimestampUtc = DateTimeOffset.FromUnixTimeMilliseconds(cursor.GetLong(5)).UtcDateTime
                });
            }
        }
        catch (Java.Lang.SecurityException ex)
        {
            // The permission can be revoked at any time in the system settings.
            _logger.LogWarning(ex, "Reading the call log was denied");
        }

        return entries;
    }

    private static CallDirection ToDirection(int type) => type switch
    {
        IncomingType or AnsweredExternallyType => CallDirection.Incoming,
        OutgoingType => CallDirection.Outgoing,
        MissedType or RejectedType or BlockedType => CallDirection.Missed,
        _ => CallDirection.Unknown
    };
}
