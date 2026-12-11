using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the Android permissions the location tracking of issue #14 relies on.</summary>
public class LocationManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Theory]
    [InlineData("android.permission.ACCESS_FINE_LOCATION")]
    [InlineData("android.permission.ACCESS_COARSE_LOCATION")]
    [InlineData("android.permission.ACCESS_BACKGROUND_LOCATION")]
    [InlineData("android.permission.FOREGROUND_SERVICE")]
    [InlineData("android.permission.FOREGROUND_SERVICE_LOCATION")]
    [InlineData("android.permission.BLUETOOTH_CONNECT")]
    public void Manifest_DeclaresTrackingPermission(string permission) =>
        Assert.Contains(Permissions(), p => (string?)p.Attribute(AndroidNs + "name") == permission);

    [Fact]
    public void Manifest_LimitsLegacyBluetoothToAndroid11()
    {
        var bluetooth = Assert.Single(Permissions(), p => (string?)p.Attribute(AndroidNs + "name") == "android.permission.BLUETOOTH");

        Assert.Equal("30", (string?)bluetooth.Attribute(AndroidNs + "maxSdkVersion"));
    }

    private static IEnumerable<XElement> Permissions() =>
        XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!.Elements("uses-permission");
}
