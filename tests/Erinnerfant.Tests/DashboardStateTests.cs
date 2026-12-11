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
    [InlineData("2026-12-11T13:05:00Z", "Eingegangen 14:05")]
    [InlineData("2026-12-10T22:30:00Z", "Eingegangen gestern, 23:30")]
    [InlineData("2026-12-08T07:15:00Z", "Eingegangen am 08.12., 08:15")]
    public void ArrivalTime_IsShownInLocalTimeRelativeToToday(string arrivedUtc, string expected)
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 12, 11, 18, 0, 0, TimeSpan.Zero), Vienna);

        var text = NoticeArrivalFormatter.Format(DateTime.Parse(arrivedUtc, null, System.Globalization.DateTimeStyles.AdjustToUniversal), time);

        Assert.Equal(expected, text);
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
