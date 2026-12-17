using Erinnerfant.Models;
using Erinnerfant.Services.Accessibility;
using Erinnerfant.Services.Dashboard;

namespace Erinnerfant.Tests;

/// <summary>Header size, appearance flags, hint arrival times and place pictures of the start page (issue #29).</summary>
public class DashboardStateTests
{
    private static readonly TimeZoneInfo Vienna = TimeZoneInfo.FindSystemTimeZoneById("Europe/Vienna");

    [Theory]
    [InlineData(false, false, DashboardHeaderMode.Expanded)]
    [InlineData(true, false, DashboardHeaderMode.NoticeBar)]
    [InlineData(false, true, DashboardHeaderMode.Collapsed)]
    [InlineData(true, true, DashboardHeaderMode.Collapsed)]
    public void HeaderMode_ScrollingWinsOverHints(bool hasNotices, bool scrolled, DashboardHeaderMode expected)
    {
        Assert.Equal(expected, DashboardHeaderState.Resolve(hasNotices, scrolled));
    }

    [Fact]
    public void Header_CollapsesAfterANoticeableScrollAndExpandsOnlyNearTheTop()
    {
        var state = new DashboardHeaderState();

        Assert.False(state.UpdateScroll(40));
        Assert.True(state.UpdateScroll(80));
        Assert.Equal(DashboardHeaderMode.Collapsed, state.Mode);

        Assert.False(state.UpdateScroll(30));
        Assert.Equal(DashboardHeaderMode.Collapsed, state.Mode);

        Assert.True(state.UpdateScroll(0));
        Assert.Equal(DashboardHeaderMode.Expanded, state.Mode);
    }

    [Fact]
    public void Header_OverTheContent_CollapsesOnlyAfterTheHeightItGivesUpHasScrolledUnderIt()
    {
        var state = new DashboardHeaderState();
        Assert.False(state.UpdateCollapseDistance(120));

        Assert.False(state.UpdateScroll(80));
        Assert.False(state.UpdateScroll(136));
        Assert.True(state.UpdateScroll(137));
        Assert.Equal(DashboardHeaderMode.Collapsed, state.Mode);

        // Back above the given up height the slim bar would leave a gap above the content, so it expands at once.
        Assert.False(state.UpdateScroll(121));
        Assert.True(state.UpdateScroll(120));
        Assert.Equal(DashboardHeaderMode.Expanded, state.Mode);
    }

    [Fact]
    public void Header_ChecksTheLastScrollOffsetAgainstANewCollapseDistance()
    {
        var state = new DashboardHeaderState();
        state.UpdateScroll(100);
        Assert.Equal(DashboardHeaderMode.Collapsed, state.Mode);

        Assert.True(state.UpdateCollapseDistance(150));
        Assert.Equal(DashboardHeaderMode.Expanded, state.Mode);

        Assert.True(state.UpdateCollapseDistance(-5));
        Assert.Equal(DashboardHeaderMode.Collapsed, state.Mode);
        Assert.Equal(0, state.CollapseDistance);
        Assert.Equal(DashboardHeaderState.CollapseOffset, state.CollapseThreshold);
        Assert.Equal(DashboardHeaderState.ExpandOffset, state.ExpandThreshold);
    }

    [Fact]
    public void Header_ShowsTheNoticeBarWhileHintsAreShownAtTheTop()
    {
        var state = new DashboardHeaderState();

        Assert.True(state.UpdateNotices(true));
        Assert.Equal(DashboardHeaderMode.NoticeBar, state.Mode);
        Assert.False(state.UpdateNotices(true));

        state.UpdateScroll(200);
        Assert.False(state.UpdateNotices(false));
        Assert.Equal(DashboardHeaderMode.Collapsed, state.Mode);
    }

    [Fact]
    public void NormalView_ShowsDecorations()
    {
        var appearance = DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal), SystemAccessibilityState.Default);

        Assert.True(appearance.ShowDecorations);
        Assert.True(appearance.AnimationsEnabled);
        Assert.Equal(HelpButtonStyle.Prominent, appearance.HelpButtonStyle);
    }

    [Fact]
    public void SimpleView_TurnsDecorationsOff()
    {
        var appearance = DashboardAppearance.Resolve(new AppSettings(Contrast: ContrastMode.Normal, SimpleView: true), SystemAccessibilityState.Default);

        Assert.False(appearance.ShowDecorations);
    }

    [Theory]
    [InlineData(ContrastMode.High, false)]
    [InlineData(ContrastMode.System, true)]
    public void HighContrast_AlwaysTurnsDecorationsOff(ContrastMode contrast, bool systemHighContrast)
    {
        var appearance = DashboardAppearance.Resolve(
            new AppSettings(Contrast: contrast, SimpleView: false),
            new SystemAccessibilityState(IsHighContrastEnabled: systemHighContrast));

        Assert.False(appearance.ShowDecorations);
    }

    [Fact]
    public void ExplicitNormalContrast_KeepsDecorationsDespiteTheDevice()
    {
        var appearance = DashboardAppearance.Resolve(
            new AppSettings(Contrast: ContrastMode.Normal),
            new SystemAccessibilityState(IsHighContrastEnabled: true));

        Assert.True(appearance.ShowDecorations);
    }

    [Fact]
    public void RemovedAnimations_TurnMotionOff()
    {
        var appearance = DashboardAppearance.Resolve(new AppSettings(), new SystemAccessibilityState(AreAnimationsReduced: true));

        Assert.False(appearance.AnimationsEnabled);
    }

    [Theory]
    [InlineData(HelpButtonStyle.Compact)]
    [InlineData(HelpButtonStyle.Hidden)]
    public void HelpButtonStyle_IsTakenFromTheSettings(HelpButtonStyle style)
    {
        Assert.Equal(style, DashboardAppearance.Resolve(new AppSettings(HelpButtonStyle: style), SystemAccessibilityState.Default).HelpButtonStyle);
    }

    [Theory]
    [InlineData(PlaceIcon.Home, PlaceTileArt.House)]
    [InlineData(PlaceIcon.Family, PlaceTileArt.House)]
    [InlineData(PlaceIcon.Pharmacy, PlaceTileArt.Pharmacy)]
    [InlineData(PlaceIcon.Doctor, PlaceTileArt.Pharmacy)]
    [InlineData(PlaceIcon.School, PlaceTileArt.School)]
    [InlineData(PlaceIcon.Park, PlaceTileArt.Generic)]
    [InlineData(PlaceIcon.None, PlaceTileArt.Generic)]
    public void PlaceTiles_GetAFittingPicture(PlaceIcon icon, PlaceTileArt expected)
    {
        Assert.Equal(expected, PlaceTileArtResolver.For(icon));
    }
}
