using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the Android permissions the background notifications of the proactive cards (#24) rely on.</summary>
public class CardManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Theory]
    [InlineData("android.permission.POST_NOTIFICATIONS")]
    [InlineData("android.permission.VIBRATE")]
    public void Manifest_DeclaresCardNotificationPermission(string permission)
    {
        var permissions = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!.Elements("uses-permission");

        Assert.Contains(permissions, p => (string?)p.Attribute(AndroidNs + "name") == permission);
    }
}
