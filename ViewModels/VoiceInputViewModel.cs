using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Speech;

namespace Erinnerfant.ViewModels;

/// <summary>
/// Reusable speech input for pages with a microphone button: listening state, button caption and
/// appending recognized text to what has been typed already.
/// </summary>
public sealed partial class VoiceInputViewModel : ObservableObject
{
    private readonly ISpeechToTextService _speechToText;
    private CancellationTokenSource? _listeningCts;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    private bool isListening;

    /// <summary>
    /// Initializes a new instance of the <see cref="VoiceInputViewModel"/> class.
    /// </summary>
    public VoiceInputViewModel(ISpeechToTextService speechToText)
    {
        _speechToText = speechToText;
    }

    /// <summary>Gets the caption of the microphone button for the current listening state.</summary>
    public string ButtonText => IsListening ? AppResources.VoiceStopButton : AppResources.VoiceSpeakButton;

    /// <summary>Requests the permissions needed for speech recognition.</summary>
    /// <returns><c>true</c> if speech input can be used.</returns>
    public Task<bool> RequestPermissionsAsync() => _speechToText.RequestPermissionsAsync();

    /// <summary>
    /// Listens until the speaker pauses or <see cref="Stop"/> is called. Recognized text is appended to
    /// <paramref name="existingText"/> and reported live through <paramref name="onTextChanged"/>.
    /// </summary>
    /// <param name="existingText">Text already typed by the user.</param>
    /// <param name="onTextChanged">Receives the combined text while speaking and the final result.</param>
    /// <remarks>Call <see cref="RequestPermissionsAsync"/> first.</remarks>
    public async Task<VoiceInputStatus> ListenAsync(string existingText, Action<string> onTextChanged)
    {
        ArgumentNullException.ThrowIfNull(onTextChanged);

        using var cts = new CancellationTokenSource();
        _listeningCts = cts;
        IsListening = true;

        var progress = new Progress<string>(partial => onTextChanged(Combine(existingText, partial)));
        try
        {
            var culture = new CultureInfo(AppResources.SpeechCulture);
            var result = await _speechToText.ListenAsync(culture, progress, cts.Token);

            if (result.IsSuccessful && result.Text.Length > 0)
            {
                onTextChanged(Combine(existingText, result.Text));
                return VoiceInputStatus.Recognized;
            }

            onTextChanged(existingText);
            return cts.IsCancellationRequested ? VoiceInputStatus.Cancelled : VoiceInputStatus.NotRecognized;
        }
        finally
        {
            IsListening = false;
            _listeningCts = null;
        }
    }

    /// <summary>Stops listening; the text recognized so far is kept.</summary>
    public void Stop() => _listeningCts?.Cancel();

    private static string Combine(string existing, string addition) =>
        string.IsNullOrWhiteSpace(existing) ? addition : $"{existing.TrimEnd()} {addition}";
}
