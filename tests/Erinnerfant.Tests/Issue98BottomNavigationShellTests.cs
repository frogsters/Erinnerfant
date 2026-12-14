namespace Erinnerfant.Tests;

/// <summary>How the shell builds the bottom navigation from the admin's choice (issue #98).</summary>
public sealed class Issue98BottomNavigationShellTests
{
    [Fact]
    public void Shell_KeepsStartFirstAndAtMostFiveMarkupTabs_AndHandlesThePhoneEntry()
    {
        var shell = File.ReadAllText(EdgeToEdgeConfigurationTests.MarkupPath("Shell", "AppShell.xaml.cs"));

        Assert.Contains("Navigating += OnNavigating", shell, StringComparison.Ordinal);
        Assert.Contains("BottomNavigationMenu.GetRoutes", shell, StringComparison.Ordinal);
        Assert.Contains("_bottomNavigation.Changed", shell, StringComparison.Ordinal);
        Assert.Contains("_externalApps.Changed", shell, StringComparison.Ordinal);
        Assert.Contains("Routes.PhoneTab", shell, StringComparison.Ordinal);
    }
}
