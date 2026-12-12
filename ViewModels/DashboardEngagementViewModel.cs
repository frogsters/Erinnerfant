using CommunityToolkit.Mvvm.ComponentModel;
using Erinnerfant.Services;
using Erinnerfant.Services.Notifications;
using Erinnerfant.Services.Proactive;
using Erinnerfant.Services.Speech;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.ViewModels;

/// <summary>
/// The gentle impulses of the start page (issue #37): the soft greeting after a longer pause, the calm breathing of
/// cards that wait for the senior and the invitation the visitor animals bring into the elephant header.
/// </summary>
public sealed partial class DashboardEngagementViewModel : ObservableObject
{
    private readonly IProactiveEngagementService _engagement;
    private readonly IGentleCueService _cues;
    private readonly ITextToSpeechService _speech;
    private readonly INavigationService _navigation;
    private readonly ILogger<DashboardEngagementViewModel> _logger;
    private CancellationTokenSource? _speaking;

    [ObservableProperty]
    private bool pulseOpenGame;

    [ObservableProperty]
    private bool pulseOpenLists;

    [ObservableProperty]
    private bool pulseNotices;

    /// <summary>
    /// Initializes a new instance of the <see cref="DashboardEngagementViewModel"/> class.
    /// </summary>
    public DashboardEngagementViewModel(
        IProactiveEngagementService engagement,
        IGentleCueService cues,
        ITextToSpeechService speech,
        INavigationService navigation,
        ILogger<DashboardEngagementViewModel> logger)
    {
        _engagement = engagement;
        _cues = cues;
        _speech = speech;
        _navigation = navigation;
        _logger = logger;
    }

    /// <summary>Updates which cards breathe; nothing moves unless <paramref name="cuesEnabled"/>.</summary>
    /// <param name="cuesEnabled">Whether attention cues are allowed: animations on, normal view, normal contrast.</param>
    /// <param name="hasOpenGame">Whether the open game card is shown.</param>
    /// <param name="hasOpenLists">Whether open lists are shown.</param>
    /// <param name="hasNotices">Whether hint cards are shown.</param>
    public void UpdateCues(bool cuesEnabled, bool hasOpenGame, bool hasOpenLists, bool hasNotices)
    {
        PulseOpenGame = cuesEnabled && hasOpenGame;
        PulseOpenLists = cuesEnabled && hasOpenLists;
        PulseNotices = cuesEnabled && hasNotices;
    }

    /// <summary>Gets the invitation of the elephant header; never throws.</summary>
    public async Task<EngagementInvitation?> GetInvitationAsync()
    {
        try
        {
            return await _engagement.GetInvitationAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Reading the header invitation failed");
            return null;
        }
    }

    /// <summary>Greets with the soft chime and, if chosen, a short spoken suggestion when the greeting is due.</summary>
    /// <returns>Whether the start page greeted.</returns>
    public async Task<bool> GreetAsync()
    {
        try
        {
            var greeting = await _engagement.TryClaimGreetingAsync();
            if (greeting is null)
            {
                return false;
            }

            await _cues.PlayAsync(withSound: true);
            if (greeting.Speak)
            {
                CancelSpeaking();
                _speaking = new CancellationTokenSource();
                await _speech.SpeakAsync(greeting.SpokenText, _speaking.Token);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Greeting on the start page failed");
            return false;
        }
    }

    /// <summary>Opens the activity of an accepted invitation with a gentle tap.</summary>
    public async Task AcceptAsync(EngagementInvitation invitation)
    {
        ArgumentNullException.ThrowIfNull(invitation);
        try
        {
            await _cues.PlayAsync(withSound: false);
            if (invitation.Route is not null)
            {
                await _navigation.GoToAsync(invitation.Route);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Opening the invitation {Activity} failed", invitation.Activity);
        }
    }

    /// <summary>Stops speaking and the cues and records the visit when the start page is left.</summary>
    public void Deactivate()
    {
        CancelSpeaking();
        UpdateCues(cuesEnabled: false, hasOpenGame: false, hasOpenLists: false, hasNotices: false);
        _engagement.MarkSeen();
    }

    private void CancelSpeaking()
    {
        _speaking?.Cancel();
        _speaking?.Dispose();
        _speaking = null;
    }
}
