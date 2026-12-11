using Erinnerfant.Services.Places;

namespace Erinnerfant.Tests;

public class PlaceLabelBuilderTests
{
    [Fact]
    public void PointOfInterest_IsTheLabel() =>
        Assert.Equal("Billa", PlaceLabelBuilder.BuildLabel(Address(feature: "Billa", street: "Hauptstraße", number: "12")));

    [Theory]
    [InlineData("12")]
    [InlineData("12a")]
    [InlineData("12-14")]
    [InlineData("3/5")]
    [InlineData("Hauptstraße 12")]
    public void HouseNumberOrStreetAddressAsFeature_FallsBackToTheStreet(string feature) =>
        Assert.Equal("Hauptstraße", PlaceLabelBuilder.BuildLabel(Address(feature: feature, street: "Hauptstraße", number: "12")));

    [Fact]
    public void WithoutStreet_TheDistrictThenTheCityIsUsed()
    {
        Assert.Equal("Stadtmitte", PlaceLabelBuilder.BuildLabel(Address(district: "Stadtmitte", city: "Graz")));
        Assert.Equal("Graz", PlaceLabelBuilder.BuildLabel(Address(feature: " ", city: "Graz")));
    }

    [Fact]
    public void NothingUsable_GivesNull()
    {
        Assert.Null(PlaceLabelBuilder.BuildLabel(null));
        Assert.Null(PlaceLabelBuilder.BuildLabel(Address()));
    }

    [Fact]
    public void Address_JoinsStreetNumberPostalCodeAndCity()
    {
        Assert.Equal("Hauptstraße 12, 1010 Wien", PlaceLabelBuilder.BuildAddress(Address(street: "Hauptstraße", number: "12", postalCode: "1010", city: "Wien")));
        Assert.Equal("Wien", PlaceLabelBuilder.BuildAddress(Address(city: "Wien")));
        Assert.Null(PlaceLabelBuilder.BuildAddress(Address()));
        Assert.Null(PlaceLabelBuilder.BuildAddress(null));
    }

    private static GeocodedAddress Address(
        string? feature = null, string? street = null, string? number = null, string? district = null, string? city = null, string? postalCode = null) =>
        new(feature, street, number, district, city, postalCode);
}
