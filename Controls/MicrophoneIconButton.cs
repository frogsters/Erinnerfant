namespace Erinnerfant.Controls;

/// <summary>
/// Compact microphone icon placed at the trailing edge of a text input. Its implicit style highlights
/// the button while <see cref="IsListening"/> is <c>true</c>, so pages only bind the state.
/// </summary>
public class MicrophoneIconButton : Button
{
    /// <summary>Identifies the <see cref="IsListening"/> property.</summary>
    public static readonly BindableProperty IsListeningProperty =
        BindableProperty.Create(nameof(IsListening), typeof(bool), typeof(MicrophoneIconButton), false);

    /// <summary>Gets or sets a value indicating whether speech input is currently listening.</summary>
    public bool IsListening
    {
        get => (bool)GetValue(IsListeningProperty);
        set => SetValue(IsListeningProperty, value);
    }
}
