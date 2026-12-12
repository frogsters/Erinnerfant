using System.Globalization;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;

namespace Erinnerfant.Services.Kiosk;

/// <summary>Turns a <see cref="KioskStatusSnapshot"/> into the texts and glyphs of the kiosk status bar.</summary>
public static class KioskStatusFormatter
{
    /// <summary>Formats <paramref name="snapshot"/>.</summary>
    public static KioskStatusPresentation Format(KioskStatusSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var time = string.Format(CultureInfo.InvariantCulture, AppResources.KioskStatusTimeFormat, snapshot.LocalTime);
        var battery = snapshot.BatteryPercent is { } percent
            ? string.Format(CultureInfo.InvariantCulture, AppResources.KioskStatusBatteryFormat, percent)
            : null;

        return new KioskStatusPresentation(
            time,
            NetworkGlyph(snapshot.Network),
            snapshot.BatteryPercent is null ? null : BatteryGlyph(snapshot),
            battery,
            snapshot.IsBatteryLow,
            snapshot.Ringer switch
            {
                KioskRingerMode.Silent => Icons.RingerSilent,
                KioskRingerMode.Vibrate => Icons.RingerVibrate,
                _ => null
            },
            Describe(snapshot));
    }

    /// <summary>Builds the screen reader text, e.g. "Statusleiste: 14:05 Uhr, WLAN verbunden, Akku 84 Prozent".</summary>
    public static string Describe(KioskStatusSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        var parts = new List<string>
        {
            string.Format(CultureInfo.InvariantCulture, AppResources.KioskStatusTimeDescriptionFormat, snapshot.LocalTime),
            snapshot.Network switch
            {
                KioskNetworkKind.Wifi => AppResources.KioskStatusNetworkWifi,
                KioskNetworkKind.Cellular => AppResources.KioskStatusNetworkCellular,
                KioskNetworkKind.Other => AppResources.KioskStatusNetworkOther,
                _ => AppResources.KioskStatusNetworkOffline
            }
        };

        if (snapshot.BatteryPercent is { } percent)
        {
            parts.Add(string.Format(CultureInfo.InvariantCulture, AppResources.KioskStatusBatteryDescriptionFormat, percent));
            if (snapshot.IsCharging)
            {
                parts.Add(AppResources.KioskStatusBatteryCharging);
            }
            else if (snapshot.IsBatteryLow)
            {
                parts.Add(AppResources.KioskStatusBatteryLow);
            }
        }

        switch (snapshot.Ringer)
        {
            case KioskRingerMode.Silent:
                parts.Add(AppResources.KioskStatusRingerSilent);
                break;
            case KioskRingerMode.Vibrate:
                parts.Add(AppResources.KioskStatusRingerVibrate);
                break;
        }

        return string.Format(CultureInfo.InvariantCulture, AppResources.KioskStatusDescriptionFormat, string.Join(", ", parts));
    }

    private static string NetworkGlyph(KioskNetworkKind network) => network switch
    {
        KioskNetworkKind.Wifi => Icons.NetworkWifi,
        KioskNetworkKind.Cellular => Icons.NetworkCellular,
        KioskNetworkKind.Other => Icons.NetworkOther,
        _ => Icons.NetworkOffline
    };

    private static string BatteryGlyph(KioskStatusSnapshot snapshot) =>
        snapshot.IsCharging ? Icons.BatteryCharging
        : snapshot.IsBatteryLow ? Icons.BatteryLow
        : Icons.Battery;
}
