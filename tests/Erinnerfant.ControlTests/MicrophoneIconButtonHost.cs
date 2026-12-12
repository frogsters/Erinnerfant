using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;

namespace Erinnerfant.Controls;

/// <summary>Stands in for the generated InitializeComponent of the app project's XAML compiler.</summary>
public partial class MicrophoneIconButton
{
    internal Border Circle { get; private set; } = null!;

    internal Label GlyphLabel { get; private set; } = null!;

    internal RoundRectangle CircleShape { get; private set; } = null!;

    private void InitializeComponent()
    {
        Erinnerfant.ControlTests.MauiMarkupHost.Inflate(this, "MicrophoneIconButton.xaml");
        Circle = this.FindByName<Border>(nameof(Circle));
        GlyphLabel = this.FindByName<Label>(nameof(GlyphLabel));
        CircleShape = this.FindByName<RoundRectangle>(nameof(CircleShape));
    }
}
