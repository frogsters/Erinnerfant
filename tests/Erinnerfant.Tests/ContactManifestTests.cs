using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the contact permissions of the address book sync (#18) and the phonebook (#97).</summary>
public class ContactManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Fact]
    public void Manifest_DeclaresContactAccess_AndCouplesCallLogToDialerCatalog()
    {
        var names = XDocument.Load(EdgeToEdgeConfigurationTests.MarkupPath("Android", "AndroidManifest.xml")).Root!
            .Elements("uses-permission")
            .Select(p => (string?)p.Attribute(AndroidNs + "name"))
            .ToList();

        Assert.Contains("android.permission.READ_CONTACTS", names);
        Assert.Contains("android.permission.WRITE_CONTACTS", names);
        if (names.Contains("android.permission.READ_CALL_LOG"))
        {
            Assert.Contains("READ_CALL_LOG", Models.PermissionOverview.PermissionCatalog.CatalogedManifestPermissions);
        }
    }
}
