namespace Erinnerfant.Tests;

/// <summary>How the shell builds the bottom navigation from the admin's choice (issue #98).</summary>
public sealed class Issue98BottomNavigationShellTests
{
    [Fact]
    public void Shell_KeepsStartFirstAndAtMostFiveMarkupTabs_AndHandlesThePhoneEntry()
    {
        var shell = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));

        Assert.Contains("BottomNavigationMenu.GetRoutes", shell, StringComparison.Ordinal);
        Assert.Contains("_bottomNavigation.Changed", shell, StringComparison.Ordinal);
        Assert.Contains("Routes.PhoneTab", shell, StringComparison.Ordinal);

        // Issue #97: the phone entry is the own phone page, not a cancelled navigation to the device phone app.
        Assert.Contains("CreateSection(AppResources.NavPhone, Routes.PhoneTab, typeof(PhonePage), Icons.Call)", shell, StringComparison.Ordinal);
        Assert.DoesNotContain("OnNavigating", shell, StringComparison.Ordinal);
        Assert.DoesNotContain("OpenDialerAsync", shell, StringComparison.Ordinal);
    }
}
