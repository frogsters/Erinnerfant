using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the Android permissions the help button of issue #21 relies on.</summary>
public class EmergencyManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Theory]
    [InlineData("android.permission.CALL_PHONE")]
    [InlineData("android.permission.ACCESS_FINE_LOCATION")]
    [InlineData("android.permission.ACCESS_COARSE_LOCATION")]
    [InlineData("android.permission.INTERNET")]
    [InlineData("android.permission.ACCESS_NETWORK_STATE")]
    public void Manifest_DeclaresHelpButtonPermission(string permission)
    {
        var permissions = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!.Elements("uses-permission");

        Assert.Contains(permissions, p => (string?)p.Attribute(AndroidNs + "name") == permission);
    }
}
