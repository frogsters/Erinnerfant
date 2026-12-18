using System.Xml.Linq;

namespace Erinnerfant.Tests;

/// <summary>Guards the Google Play readiness of the Android manifest and the call detection components (issue #69).</summary>
public class PlayStoreManifestTests
{
    private static readonly XNamespace AndroidNs = "http://schemas.android.com/apk/res/android";

    [Theory]
    [InlineData("WRITE_CALL_LOG")]
    [InlineData("REQUEST_IGNORE_BATTERY_OPTIMIZATIONS")]
    [InlineData("QUERY_ALL_PACKAGES")]
    public void Manifest_DoesNotDeclareRestrictedPermission(string permission)
    {
        var declared = XDocument.Load(SourcePath("Platforms", "Android", "AndroidManifest.xml")).Descendants()
            .Where(e => e.Name.LocalName.StartsWith("uses-permission", StringComparison.Ordinal))
            .Select(e => (string?)e.Attribute(AndroidNs + "name"));
        Assert.DoesNotContain("android.permission." + permission, declared);
        foreach (var file in Directory.EnumerateFiles(SourcePath("Platforms", "Android"), "*.cs", SearchOption.AllDirectories))
        {
            var source = File.ReadAllText(file);
            Assert.False(source.Contains("UsesPermission", StringComparison.Ordinal) && source.Contains(permission, StringComparison.Ordinal), file);
        }
    }

    [Fact]
    public void Manifest_DeclaresPhoneStateForCallDetection()
    {
        var permissions = XDocument.Load(SourcePath("Platforms", "Android", "AndroidManifest.xml")).Root!.Elements("uses-permission")
            .Select(p => (string?)p.Attribute(AndroidNs + "name"))
            .ToList();

        Assert.Contains("android.permission.READ_PHONE_STATE", permissions);
        Assert.Contains("android.permission.READ_CONTACTS", permissions);
    }

    [Fact]
    public void ReadCallLog_IsAllowedOnlyTogetherWithDialerRoleAndCatalogEntry()
    {
        var permissions = XDocument.Load(SourcePath("Platforms", "Android", "AndroidManifest.xml")).Root!.Elements("uses-permission")
            .Select(p => (string?)p.Attribute(AndroidNs + "name"))
            .ToList();
        Assert.Contains("android.permission.READ_CALL_LOG", permissions);

        var inCall = ReadSource("Platforms", "Android", "Services", "Phone", "ErinnerfantInCallService.cs");
        Assert.Contains("BIND_INCALL_SERVICE", inCall, StringComparison.Ordinal);
        Assert.Contains("android.telecom.InCallService", inCall, StringComparison.Ordinal);
        Assert.Contains("READ_CALL_LOG", Models.PermissionOverview.PermissionCatalog.CatalogedManifestPermissions);

        foreach (var root in new[] { "Platforms", "Services", "ViewModels" })
        {
            foreach (var file in Directory.EnumerateFiles(SourcePath(root), "*.cs", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(file);
                var source = File.ReadAllText(file);
                if (name is "AndroidCallLogSource.cs")
                {
                    Assert.Contains("_dialer.IsDefaultDialer", source, StringComparison.Ordinal);
                    continue;
                }

                Assert.DoesNotContain("CallLog.Calls", source, StringComparison.Ordinal);
                if (name is not "AndroidPermissionPlatform.cs")
                {
                    Assert.DoesNotContain("Permission.ReadCallLog", source, StringComparison.Ordinal);
                }
            }
        }
    }

    [Fact]
    public void CallScreeningService_IsRegisteredAndAllowsEveryCallFirst()
    {
        var source = ReadSource("Platforms", "Android", "Services", "ErinnerfantCallScreeningService.cs");

        Assert.Contains("Permission = \"android.permission.BIND_SCREENING_SERVICE\"", source, StringComparison.Ordinal);
        Assert.Contains("Exported = true", source, StringComparison.Ordinal);
        Assert.Contains("[IntentFilter(new[] { \"android.telecom.CallScreeningService\" })]", source, StringComparison.Ordinal);
        Assert.Contains(": CallScreeningService", source, StringComparison.Ordinal);

        var respond = source.IndexOf("RespondToCall(callDetails, new CallResponse.Builder().Build()!)", StringComparison.Ordinal);
        var handOff = source.IndexOf("OnCallScreenedAsync", StringComparison.Ordinal);
        Assert.True(respond > 0 && respond < handOff, "The call must be allowed before anything else happens.");
        Assert.DoesNotContain("SetDisallowCall", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetRejectCall", source, StringComparison.Ordinal);
        Assert.DoesNotContain("SetSilenceCall", source, StringComparison.Ordinal);
    }

    [Fact]
    public void CallStateReceiver_ListensToThePhoneState()
    {
        var source = ReadSource("Platforms", "Android", "Services", "CallStateReceiver.cs");

        Assert.Contains("[BroadcastReceiver(", source, StringComparison.Ordinal);
        Assert.Contains("TelephonyManager.ActionPhoneStateChanged", source, StringComparison.Ordinal);
        Assert.Contains("GoAsync()", source, StringComparison.Ordinal);
    }

    [Fact]
    public void RoleSetup_UsesTheRoleManager()
    {
        var source = ReadSource("Platforms", "Android", "Services", "AndroidCallDetectionAccess.cs");

        Assert.Contains("IsRoleHeld(RoleManager.RoleCallScreening)", source, StringComparison.Ordinal);
        Assert.Contains("CreateRequestRoleIntent(RoleManager.RoleCallScreening)", source, StringComparison.Ordinal);
        Assert.Contains("OnRoleRequestResult", ReadSource("Platforms", "Android", "MainActivity.cs"), StringComparison.Ordinal);
    }

    private static string ReadSource(params string[] parts) => File.ReadAllText(SourcePath(parts));

    private static string SourcePath(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Erinnerfant.sln")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine([directory!.FullName, .. parts]);
    }
}
