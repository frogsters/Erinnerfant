using Android.Content;
using Android.Telephony;
using Erinnerfant.Services.Phone;
using AndroidApplication = Android.App.Application;

namespace Erinnerfant.Platforms.Android.Services.Phone;

/// <summary>
/// <see cref="IPhoneNumberFormatter"/> over <see cref="PhoneNumberUtils.FormatNumber(string, string)"/> with the country of the
/// mobile network, or of the SIM card, or Austria.
/// </summary>
public sealed class AndroidPhoneNumberFormatter : IPhoneNumberFormatter
{
    private const string FallbackCountry = "AT";

    /// <inheritdoc />
    public string Format(string? phoneNumber)
    {
        var number = phoneNumber?.Trim() ?? string.Empty;
        if (number.Length == 0)
        {
            return number;
        }

        try
        {
            return PhoneNumberUtils.FormatNumber(number, CountryIso()) ?? number;
        }
        catch (Java.Lang.Exception)
        {
            return number;
        }
    }

    private static string CountryIso()
    {
        var telephony = AndroidApplication.Context.GetSystemService(Context.TelephonyService) as TelephonyManager;
        var iso = telephony?.NetworkCountryIso;
        if (string.IsNullOrEmpty(iso))
        {
            iso = telephony?.SimCountryIso;
        }

        return string.IsNullOrEmpty(iso) ? FallbackCountry : iso.ToUpperInvariant();
    }
}
