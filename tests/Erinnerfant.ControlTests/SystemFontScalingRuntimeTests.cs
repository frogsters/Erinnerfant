using Erinnerfant.Controls;
using Microsoft.Maui.Controls;

namespace Erinnerfant.ControlTests;

/// <summary>
/// Runs the switch that keeps the caregiver pages free of the device font scale (issue #109) on real MAUI controls.
/// </summary>
public sealed class SystemFontScalingRuntimeTests
{
    [Fact]
    public void SwitchedOff_AppliesToExistingAndLaterTextControls()
    {
        var label = new Label();
        var layout = new VerticalStackLayout { label };
        var page = new ContentPage { Content = layout };

        SystemFontScaling.SetIsEnabled(page, false);
        var button = new Button();
        var entry = new Entry();
        layout.Add(button);
        layout.Add(new ContentView { Content = entry });

        Assert.False(label.FontAutoScalingEnabled);
        Assert.False(button.FontAutoScalingEnabled);
        Assert.False(entry.FontAutoScalingEnabled);
    }

    [Fact]
    public void SwitchedOffInXamlOrder_AppliesToContentSetAfterwards()
    {
        var page = new ContentPage();
        SystemFontScaling.SetIsEnabled(page, false);
        var label = new Label();

        page.Content = new VerticalStackLayout { label };

        Assert.False(label.FontAutoScalingEnabled);
    }

    [Fact]
    public void PartSwitchedBackOn_KeepsTheDeviceFontScale()
    {
        var preview = new Label();
        var previewCard = new Border { Content = preview };
        SystemFontScaling.SetIsEnabled(previewCard, true);
        var other = new Label();
        var page = new ContentPage { Content = new VerticalStackLayout { previewCard, other } };

        SystemFontScaling.SetIsEnabled(page, false);

        Assert.True(preview.FontAutoScalingEnabled);
        Assert.False(other.FontAutoScalingEnabled);
    }

    [Fact]
    public void SwitchedOnAgain_RestoresOnlyWhatItChanged()
    {
        var label = new Label();
        var fixedLabel = new Label { FontAutoScalingEnabled = false };
        var page = new ContentPage { Content = new VerticalStackLayout { label, fixedLabel } };

        SystemFontScaling.SetIsEnabled(page, false);
        SystemFontScaling.SetIsEnabled(page, true);

        Assert.True(label.FontAutoScalingEnabled);
        Assert.False(fixedLabel.FontAutoScalingEnabled);
    }

    [Fact]
    public void Default_LeavesTheDeviceFontScaleOn()
    {
        var label = new Label();
        _ = new ContentPage { Content = new VerticalStackLayout { label } };

        Assert.True(label.FontAutoScalingEnabled);
    }
}
