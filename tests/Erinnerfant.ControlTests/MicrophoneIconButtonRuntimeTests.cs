using Erinnerfant.Controls;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Graphics;

namespace Erinnerfant.ControlTests;

/// <summary>
/// Creates the microphone button with its central styles in every theme. The implicit style is applied by the
/// VisualElement base constructor, before InitializeComponent has built the circle, which crashed the app when
/// the daily log opened.
/// </summary>
public class MicrophoneIconButtonRuntimeTests
{
    public static TheoryData<string> Themes() => [.. MauiMarkupHost.Themes];

    [Theory]
    [MemberData(nameof(Themes))]
    public void Constructor_AppliesTheImplicitStyleWithoutFailing(string theme) =>
        MauiMarkupHost.WithApplication(theme, () =>
        {
            var button = new MicrophoneIconButton();

            Assert.NotNull(button.Circle);
            Assert.Equal(button.FillColor, button.Circle.BackgroundColor);
            Assert.Equal(button.TextColor, button.GlyphLabel.TextColor);
            Assert.Equal(button.BorderWidth, button.Circle.StrokeThickness);
        });

    [Theory]
    [MemberData(nameof(Themes))]
    public void GameStyle_AppliesAfterTheControlWasBuilt(string theme) =>
        MauiMarkupHost.WithApplication(theme, () =>
        {
            var button = new MicrophoneIconButton();
            button.Style = (Style)Application.Current!.Resources["GameMicrophoneButton"];

            Assert.Equal(26d, button.FontSize);
            Assert.Equal(26d, button.CornerRadius);
            Assert.Equal(button.FillColor, button.Circle.BackgroundColor);
            Assert.Equal(26d, button.GlyphLabel.FontSize);
        });

    [Theory]
    [MemberData(nameof(Themes))]
    public void RestingState_DrawsTheGlyphInAColorDifferentFromItsFill(string theme) =>
        MauiMarkupHost.WithApplication(theme, () =>
        {
            var button = new MicrophoneIconButton();
            new Grid().Add(button);

            Assert.NotNull(button.TextColor);
            Assert.NotEqual(button.FillColor, button.TextColor);
            Assert.Equal(Erinnerfant.Resources.Icons.Microphone, button.GlyphLabel.Text);
        });

    [Theory]
    [MemberData(nameof(Themes))]
    public void Listening_SwitchesToTheHighlightedColors(string theme) =>
        MauiMarkupHost.WithApplication(theme, () =>
        {
            var button = new MicrophoneIconButton();
            var resting = button.FillColor;

            button.IsListening = true;
            var highlighted = button.FillColor;
            button.IsListening = false;

            Assert.NotEqual(resting, highlighted);
            Assert.Equal(resting, button.FillColor);
            Assert.Equal(button.FillColor, button.Circle.BackgroundColor);
        });

    [Fact]
    public void EmptyTextAndMissingColor_FallBackWithoutFailing() =>
        MauiMarkupHost.WithApplication("LightNormal", () =>
        {
            var button = new MicrophoneIconButton { Text = null!, TextColor = null };

            Assert.Equal(Erinnerfant.Resources.Icons.Microphone, button.GlyphLabel.Text);
        });
}
