using System.Globalization;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Emergency;

/// <summary>Builds the text message of a help request (issue #33): the friendly help message and, if known, a map link.</summary>
public static class EmergencySmsText
{
    /// <summary>Gets the Google Maps link of a position, always with a decimal point.</summary>
    public static string CreateMapsLink(EmergencyLocation location)
    {
        ArgumentNullException.ThrowIfNull(location);
        return string.Create(
            CultureInfo.InvariantCulture,
            $"https://maps.google.com/?q={location.Coordinate.Latitude:0.######},{location.Coordinate.Longitude:0.######}");
    }

    /// <summary>Gets the text of the message.</summary>
    /// <param name="message">The help message, e.g. with the senior's name.</param>
    /// <param name="location">The position, or <c>null</c> if none could be determined.</param>
    public static string Create(string message, EmergencyLocation? location)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(message);
        return location is null
            ? string.Format(CultureInfo.CurrentCulture, AppResources.EmergencySmsWithoutLocationFormat, message)
            : string.Format(CultureInfo.CurrentCulture, AppResources.EmergencySmsWithLocationFormat, message, CreateMapsLink(location));
    }

    /// <summary>Gets the text of the clearly marked test message sent from the emergency settings (issue #51).</summary>
    /// <param name="location">The position, or <c>null</c> if none could be determined.</param>
    public static string CreateTest(EmergencyLocation? location) => Create(AppResources.EmergencyTestSmsMessage, location);
}
