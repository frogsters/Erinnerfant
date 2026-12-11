using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the Android permission the address book sync of issue #18 relies on.</summary>
public class ContactManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Fact]
    public void Manifest_DeclaresReadContactsOnly()
    {
        var names = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!
            .Elements("uses-permission")
            .Select(p => (string?)p.Attribute(AndroidNs + "name"))
            .ToList();

        Assert.Contains("android.permission.READ_CONTACTS", names);
        Assert.DoesNotContain("android.permission.WRITE_CONTACTS", names);
    }
}
