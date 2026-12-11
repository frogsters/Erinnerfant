using System.Text.RegularExpressions;

namespace Erinnerfant.Services.Places;

/// <summary>
/// Derives the generic name of an automatically detected place from reverse geocoding: the point of
/// interest ("Billa"), otherwise the street, the district ("Stadtmitte") or the city.
/// </summary>
public static partial class PlaceLabelBuilder
{
    /// <summary>Gets the generic name, or <c>null</c> if the address has no usable part.</summary>
    public static string? BuildLabel(GeocodedAddress? address)
    {
        if (address is null)
        {
            return null;
        }

        var feature = Clean(address.FeatureName);
        var street = Clean(address.Thoroughfare);
        if (feature is not null && !IsAddressLike(feature, street, Clean(address.SubThoroughfare)))
        {
            return feature;
        }

        return street ?? Clean(address.SubLocality) ?? Clean(address.Locality);
    }

    /// <summary>Gets a one-line postal address such as "Hauptstraße 1, 1010 Wien", or <c>null</c>.</summary>
    public static string? BuildAddress(GeocodedAddress? address)
    {
        if (address is null)
        {
            return null;
        }

        var street = Join(" ", Clean(address.Thoroughfare), Clean(address.SubThoroughfare));
        var city = Join(" ", Clean(address.PostalCode), Clean(address.Locality));
        return Join(", ", street, city);
    }

    /// <summary>Platform geocoders often put the house number or the street address into the feature name.</summary>
    private static bool IsAddressLike(string feature, string? street, string? houseNumber) =>
        HouseNumber().IsMatch(feature)
        || string.Equals(feature, houseNumber, StringComparison.OrdinalIgnoreCase)
        || (street is not null && feature.Contains(street, StringComparison.OrdinalIgnoreCase));

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Join(string separator, params string?[] parts)
    {
        var present = parts.Where(p => p is not null).ToArray();
        return present.Length == 0 ? null : string.Join(separator, present);
    }

    [GeneratedRegex(@"^\d+\s*[a-zA-Z]?(\s*[-/]\s*\d+[a-zA-Z]?)*$")]
    private static partial Regex HouseNumber();
}
