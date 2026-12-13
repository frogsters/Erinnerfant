using System.Text.Json;
using System.Text.Json.Serialization;
using Erinnerfant.Models;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// Trim-safe JSON of the state an <see cref="ICallTrackingStore"/> keeps in the platform preferences.
/// </summary>
public static class CallTrackingSerializer
{
    /// <summary>Serializes the call in progress.</summary>
    public static string Serialize(CallSession session) => JsonSerializer.Serialize(session, CallTrackingJsonContext.Default.CallSession);

    /// <summary>Serializes the finished calls.</summary>
    public static string Serialize(IReadOnlyList<CallLogEntry> calls) =>
        JsonSerializer.Serialize(calls.ToList(), CallTrackingJsonContext.Default.ListCallLogEntry);

    /// <summary>Reads the call in progress; <c>null</c> for missing or unreadable data.</summary>
    public static CallSession? DeserializeSession(string? json) =>
        TryRead(json, j => JsonSerializer.Deserialize(j, CallTrackingJsonContext.Default.CallSession));

    /// <summary>Reads the finished calls; empty for missing or unreadable data.</summary>
    public static IReadOnlyList<CallLogEntry> DeserializeHistory(string? json) =>
        TryRead(json, j => JsonSerializer.Deserialize(j, CallTrackingJsonContext.Default.ListCallLogEntry)) ?? [];

    private static T? TryRead<T>(string? json, Func<string, T?> read)
        where T : class
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return read(json);
        }
        catch (JsonException)
        {
            // Corrupt state must never break call detection; the next call starts fresh.
            return null;
        }
    }
}

/// <summary>Source-generated JSON metadata of <see cref="CallTrackingSerializer"/>.</summary>
[JsonSerializable(typeof(CallSession))]
[JsonSerializable(typeof(List<CallLogEntry>))]
internal sealed partial class CallTrackingJsonContext : JsonSerializerContext
{
}
