using Android.Content;
using Android.Provider;
using Erinnerfant.Models;
using Erinnerfant.Services.Calendar;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Platforms.Android.Services;

/// <summary>
/// Reads event instances (including recurring events) from the Android calendar provider.
/// </summary>
public sealed class AndroidDeviceCalendarSource : IDeviceCalendarSource
{
    private static readonly string[] Projection =
    {
        CalendarContract.Instances.EventId,
        CalendarContract.Instances.Begin,
        CalendarContract.Instances.InterfaceConsts.Title,
        CalendarContract.Instances.InterfaceConsts.EventLocation
    };

    private readonly ILogger<AndroidDeviceCalendarSource> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="AndroidDeviceCalendarSource"/> class.
    /// </summary>
    public AndroidDeviceCalendarSource(ILogger<AndroidDeviceCalendarSource> logger)
    {
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Appointment>?> GetAppointmentsAsync(
        DateTime from,
        DateTime to,
        CancellationToken cancellationToken = default)
    {
        if (!await EnsurePermissionAsync())
        {
            _logger.LogInformation("Calendar permission not granted");
            return null;
        }

        return await Task.Run(() => Query(from, to, cancellationToken), cancellationToken);
    }

    private static async Task<bool> EnsurePermissionAsync()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.CalendarRead>();
        if (status != PermissionStatus.Granted)
        {
            status = await MainThread.InvokeOnMainThreadAsync(Permissions.RequestAsync<Permissions.CalendarRead>);
        }

        return status == PermissionStatus.Granted;
    }

    private static List<Appointment> Query(DateTime from, DateTime to, CancellationToken cancellationToken)
    {
        var builder = CalendarContract.Instances.ContentUri!.BuildUpon()!;
        ContentUris.AppendId(builder, ToUnixMilliseconds(from));
        ContentUris.AppendId(builder, ToUnixMilliseconds(to));

        var appointments = new List<Appointment>();
        using var cursor = Platform.AppContext.ContentResolver?.Query(
            builder.Build()!,
            Projection,
            selection: null,
            selectionArgs: null,
            sortOrder: $"{CalendarContract.Instances.Begin} ASC");

        if (cursor is null)
        {
            return appointments;
        }

        while (cursor.MoveToNext())
        {
            cancellationToken.ThrowIfCancellationRequested();

            var eventId = cursor.GetLong(0);
            var begin = cursor.GetLong(1);
            appointments.Add(new Appointment
            {
                Id = CreateId(eventId, begin),
                DateTime = DateTimeOffset.FromUnixTimeMilliseconds(begin).LocalDateTime,
                Title = cursor.GetString(2) ?? string.Empty,
                Location = cursor.IsNull(3) ? null : cursor.GetString(3)
            });
        }

        return appointments;
    }

    private static long ToUnixMilliseconds(DateTime value) =>
        new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Local)).ToUnixTimeMilliseconds();

    // Stable id per occurrence so recurring instances stay distinct.
    private static Guid CreateId(long eventId, long begin)
    {
        var bytes = new byte[16];
        BitConverter.GetBytes(eventId).CopyTo(bytes, 0);
        BitConverter.GetBytes(begin).CopyTo(bytes, 8);
        return new Guid(bytes);
    }
}
