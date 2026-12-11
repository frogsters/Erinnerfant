using System.Globalization;
using Erinnerfant.Models;
using Erinnerfant.Resources;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Calls;

/// <summary>
/// <see cref="ICallNotificationService"/> delivering the gentle reminder to note a finished call on the channel chosen in
/// the settings (issue #33): the Android system notification of the platform, a hint card on the start page, or both.
/// </summary>
public sealed class CallNoteReminderService : ICallNotificationService
{
    private readonly ICallNotificationService _systemNotifications;
    private readonly ICardService _cards;
    private readonly ISettingsService _settings;
    private readonly ILogger<CallNoteReminderService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="CallNoteReminderService"/> class.
    /// </summary>
    /// <param name="systemNotifications">The platform's system notification of the call note.</param>
    /// <param name="cards">The central card system for the hint card.</param>
    /// <param name="settings">The settings with the chosen channel.</param>
    /// <param name="logger">The logger.</param>
    public CallNoteReminderService(
        ICallNotificationService systemNotifications,
        ICardService cards,
        ISettingsService settings,
        ILogger<CallNoteReminderService> logger)
    {
        _systemNotifications = systemNotifications;
        _cards = cards;
        _settings = settings;
        _logger = logger;
    }

    /// <inheritdoc />
    /// <remarks>The hint card needs no permission, so only the notification-only channel depends on the system.</remarks>
    public bool CanNotify => Channel != CallNoteReminderChannel.AndroidNotificationOnly || _systemNotifications.CanNotify;

    private CallNoteReminderChannel Channel => _settings.Current.CallNoteReminderChannel;

    /// <summary>Gets the source key of the hint card of a call.</summary>
    public static string CreateSourceKey(Guid callRecordId) =>
        string.Create(CultureInfo.InvariantCulture, $"call-note:{callRecordId:N}");

    /// <summary>Gets the shell location opening the note of a call with voice input ready.</summary>
    public static string CreateNoteRoute(Guid callRecordId) =>
        string.Create(CultureInfo.InvariantCulture, $"{Routes.CallLog}/{Routes.CallNote}?callRecordId={callRecordId:D}&startVoiceInput=true");

    /// <inheritdoc />
    public async Task ShowCallNoteRequestAsync(CallRecord call, string callerName)
    {
        ArgumentNullException.ThrowIfNull(call);
        var channel = Channel;
        var delivered = false;
        Exception? failure = null;

        if (channel != CallNoteReminderChannel.DashboardCardOnly && _systemNotifications.CanNotify)
        {
            try
            {
                await _systemNotifications.ShowCallNoteRequestAsync(call, callerName).ConfigureAwait(false);
                delivered = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "The system notification for call {CallRecordId} failed", call.Id);
                failure = ex;
            }
        }

        if (channel != CallNoteReminderChannel.AndroidNotificationOnly)
        {
            try
            {
                await _cards.PublishAsync(CreateCard(call, callerName)).ConfigureAwait(false);
                delivered = true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "The hint card for call {CallRecordId} failed", call.Id);
                failure = ex;
            }
        }

        if (!delivered && failure is not null)
        {
            throw new InvalidOperationException($"The reminder for call {call.Id} could not be delivered.", failure);
        }

        _logger.LogInformation("Reminder for call {CallRecordId} delivered via {Channel}", call.Id, channel);
    }

    /// <inheritdoc />
    public void Cancel(Guid callRecordId)
    {
        try
        {
            _systemNotifications.Cancel(callRecordId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Removing the notification of call {CallRecordId} failed", callRecordId);
        }

        _ = CompleteCardAsync(callRecordId);
    }

    /// <summary>Builds the hint card of a finished call.</summary>
    public static ProactiveCard CreateCard(CallRecord call, string callerName)
    {
        ArgumentNullException.ThrowIfNull(call);
        return new ProactiveCard
        {
            SourceKey = CreateSourceKey(call.Id),
            CardType = ProactiveCardType.CallNote,
            Title = string.Format(CultureInfo.CurrentCulture, AppResources.CallNoteCardTitleFormat, callerName),
            ShortText = AppResources.CallNoteCardText,
            DetailText = AppResources.CallNoteCardDetail,
            IconGlyph = Icons.Call,
            Accent = ProactiveCardAccent.Primary,
            PrimaryAction = ProactiveCardAction.Navigate,
            PrimaryActionPayload = CreateNoteRoute(call.Id),
            SecondaryActions = ProactiveCardSecondaryActions.Later | ProactiveCardSecondaryActions.Dismiss
        };
    }

    private async Task CompleteCardAsync(Guid callRecordId)
    {
        try
        {
            var card = await _cards.FindBySourceKeyAsync(CreateSourceKey(callRecordId)).ConfigureAwait(false);
            if (card is { Status: ProactiveCardStatus.Active or ProactiveCardStatus.Parked })
            {
                await _cards.CompleteAsync(card.Id).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Completing the hint card of call {CallRecordId} failed", callRecordId);
        }
    }
}
