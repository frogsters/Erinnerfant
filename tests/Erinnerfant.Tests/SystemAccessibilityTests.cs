using Erinnerfant.Services.Accessibility;

namespace Erinnerfant.Tests;

public class SystemAccessibilityTests
{
    [Fact]
    public void Default_IsNormalFontWithoutHighContrast()
    {
        var state = SystemAccessibilityState.Default;

        Assert.Equal(1.0, state.FontScale);
        Assert.False(state.IsHighContrastEnabled);
        Assert.False(state.IsFontEnlarged);
    }

    [Theory]
    [InlineData(0.85, false)]
    [InlineData(1.0, false)]
    [InlineData(1.3, true)]
    public void IsFontEnlarged_IsTrueAboveTheDefaultScale(double fontScale, bool expected)
    {
        Assert.Equal(expected, new SystemAccessibilityState(fontScale).IsFontEnlarged);
    }

    [Fact]
    public void DefaultService_ReportsTheDefaultStateAndNeverChanges()
    {
        var service = new DefaultSystemAccessibilityService();
        var raised = false;
        service.Changed += (_, _) => raised = true;

        service.Refresh();

        Assert.Same(SystemAccessibilityState.Default, service.Current);
        Assert.False(raised);
    }
}
