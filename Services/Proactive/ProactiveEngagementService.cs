using System.Globalization;
using Erinnerfant.Data;
using Erinnerfant.Models;
using Erinnerfant.Models.Quiz;
using Erinnerfant.Resources.Strings;
using Erinnerfant.Services.Cards;
using Erinnerfant.Services.DataPool;
using Erinnerfant.Services.Diary;
using Erinnerfant.Services.Features;
using Erinnerfant.Services.Lists;
using Erinnerfant.Services.Settings;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Proactive;

/// <summary>Default <see cref="IProactiveEngagementService"/> on the game sessions, the lists and the card system.</summary>
public sealed class ProactiveEngagementService : IProactiveEngagementService
{
    private readonly IGameSessionRepository _sessions;
    private readonly IListService _lists;
    private readonly ICardService _cards;
    private readonly IDataPoolService _dataPool;
    private readonly IFeatureFlagService _features;
    private readonly ISettingsService _settings;
    private readonly IEngagementStateStore _state;
    private readonly ProactiveEngagementOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ProactiveEngagementService> _logger;

    /// <summary>
    /// Initializes a new instance of the <see cref="ProactiveEngagementService"/> class.
    /// </summary>
    public ProactiveEngagementService(
        IGameSessionRepository sessions,
        IListService lists,
        ICardService cards,
        IDataPoolService dataPool,
        IFeatureFlagService features,
        ISettingsService settings,
        IEngagementStateStore state,
        ProactiveEngagementOptions options,
        TimeProvider timeProvider,
        ILogger<ProactiveEngagementService> logger)
    {
        _sessions = sessions;
        _lists = lists;
        _cards = cards;
        _dataPool = dataPool;
        _features = features;
        _settings = settings;
        _state = state;
        _options = options;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<EngagementSnapshot> GetSnapshotAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var gamesAvailable = _features.IsEnabled(FeatureNames.Games);
            var session = gamesAvailable ? await _sessions.GetLatestAsync().ConfigureAwait(false) : null;
            var hasOpenGame = session?.QuizType is QuizType.ImagePuzzle or QuizType.FindHugo or QuizType.DiceQuiz;

            cancellationToken.ThrowIfCancellationRequested();
            List? openList = null;
            if (_features.IsEnabled(FeatureNames.Lists))
            {
                openList = (await _lists.GetActiveListsAsync().ConfigureAwait(false))
                    .FirstOrDefault(l => l.Counts.Total > 0 && l.Counts.Checked < l.Counts.Total)
                    ?.List;
            }

            var diaryAvailable = _features.IsEnabled(FeatureNames.DailyLog);
            var daysWithoutDiaryEntry = diaryAvailable ? await ReadDaysWithoutDiaryEntryAsync(cancellationToken).ConfigureAwait(false) : null;
            return new EngagementSnapshot(gamesAvailable, hasOpenGame, openList?.Title, diaryAvailable, daysWithoutDiaryEntry, openList?.Id);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The impulses are a friendly extra; without the snapshot they simply suggest a walk or a call.
            _logger.LogError(ex, "Reading what is waiting for the impulses failed");
            return EngagementSnapshot.Empty;
        }
    }

    /// <summary>Reads how long ago the last personal diary entry was; unknown while the entries cannot be read completely.</summary>
    private async Task<int?> ReadDaysWithoutDiaryEntryAsync(CancellationToken cancellationToken)
    {
        try
        {
            var today = DateOnly.FromDateTime(_timeProvider.GetLocalNow().DateTime);
            var range = new DataPoolRange(today.AddDays(-DiaryGapPolicy.LookbackDays), today);
            var result = await _dataPool.GetEntriesAsync(range, [DataPoolSourceKind.Event], cancellationToken).ConfigureAwait(false);

            // A source that failed may hold the missing entry, so no gap is claimed from an incomplete read.
            return result.IsComplete ? DiaryGapPolicy.GetDaysWithoutEntry(result.Entries, today) : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the last diary entry for the impulses failed");
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<AppOpenGreetingCue?> TryClaimGreetingAsync(CancellationToken cancellationToken = default)
    {
        var settings = _settings.Current;
        var now = _timeProvider.GetUtcNow();
        var localNow = _timeProvider.GetLocalNow().DateTime;
        var isDue = ProactiveEngagementPlanner.IsGreetingDue(
            settings.AppOpenGreeting,
            now,
            TimeOnly.FromDateTime(localNow),
            _state.LastSeenUtc,
            _state.LastGreetingUtc,
            QuietHours.For(settings.QuietHours),
            _options);
        _state.LastSeenUtc = now;
        if (!isDue)
        {
            return null;
        }

        _state.LastGreetingUtc = now;
        var snapshot = await GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        var activity = ProactiveEngagementPlanner.ChooseActivity(
            snapshot,
            ProactiveEngagementPlanner.GetPartOfDay(TimeOnly.FromDateTime(localNow)),
            DateOnly.FromDateTime(localNow),
            settings.CheckInsPerDay);
        var invitation = EngagementTexts.CreateInvitation(activity, snapshot);
        _logger.LogInformation("Start page greets with {Activity}", activity);
        return new AppOpenGreetingCue(
            invitation,
            settings.AppOpenGreeting == AppOpenGreeting.ChimeAndVoice,
            string.Format(CultureInfo.CurrentCulture, AppResources.AppOpenGreetingSpokenFormat, invitation.Text));
    }

    /// <inheritdoc />
    public async Task<EngagementInvitation?> GetInvitationAsync(CancellationToken cancellationToken = default)
    {
        var snapshot = await GetSnapshotAsync(cancellationToken).ConfigureAwait(false);
        if ((snapshot.GamesAvailable && snapshot.HasOpenGame) || snapshot.OpenListTitle is not null)
        {
            var localNow = _timeProvider.GetLocalNow().DateTime;
            var activity = ProactiveEngagementPlanner.ChooseActivity(
                snapshot,
                ProactiveEngagementPlanner.GetPartOfDay(TimeOnly.FromDateTime(localNow)),
                DateOnly.FromDateTime(localNow));
            return EngagementTexts.CreateInvitation(activity, snapshot);
        }

        try
        {
            var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
            var checkIn = (await _cards.GetVisibleCardsAsync().ConfigureAwait(false))
                .Where(c => c.CardType == ProactiveCardType.CheckIn && c.IsVisibleAt(nowUtc))
                .MaxBy(c => c.CreatedAtUtc);
            return checkIn is null
                ? null
                : new EngagementInvitation(
                    EngagementActivity.Walk,
                    checkIn.ShortText,
                    checkIn.PrimaryAction == ProactiveCardAction.Navigate ? checkIn.PrimaryActionPayload : null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Reading the waiting check-in failed");
            return null;
        }
    }

    /// <inheritdoc />
    public void MarkSeen()
    {
        try
        {
            _state.LastSeenUtc = _timeProvider.GetUtcNow();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Recording the start page visit failed");
        }
    }
}
