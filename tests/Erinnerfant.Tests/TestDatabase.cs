using Erinnerfant.Data;
using Microsoft.Extensions.Logging.Abstractions;

namespace Erinnerfant.Tests;

/// <summary>
/// A real SQLite database in a temporary file, deleted on dispose.
/// </summary>
internal sealed class TestDatabase : IAsyncDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"erinnerfant-test-{Guid.NewGuid():N}.db3");
    private readonly SqliteConnectionProvider _provider;

    public TestDatabase()
    {
        _provider = new SqliteConnectionProvider(new DatabaseOptions(_path), NullLogger<SqliteConnectionProvider>.Instance);
        Lists = new ListRepository(_provider);
        Database = new DatabaseService(_provider);
        People = new PersonRepository(_provider);
        Features = new FeatureFlagRepository(_provider);
        Calls = new CallRecordRepository(_provider);
        Places = new PlaceRepository(_provider);
        History = new LocationHistoryRepository(_provider);
        TrackingSettings = new PlaceTrackingSettingsStore(_provider);
        Contacts = new ContactRepository(_provider);
        EmergencyAlerts = new EmergencyAlertRepository(_provider);
        EmergencySettings = new EmergencySettingsStore(_provider);
        Cards = new CardRepository(_provider);
        ScoringExclusions = new ScoringExclusionRepository(_provider);
        ProactiveDeliveries = new ProactiveDeliveryRepository(_provider);
        Scores = new ScoreRepository(_provider);
        HighScores = new QuizHighScoreRepository(_provider);
        GameSessions = new GameSessionRepository(_provider);
        QuizControls = new QuizControlRepository(_provider);
        ProfileAnswers = new ProfileAnswerRepository(_provider);
        DiceQuizRounds = new DiceQuizRoundRepository(_provider);
        DrawingRounds = new DrawingRoundRepository(_provider);
        Alarms = new AlarmRepository(_provider);
    }

    public ISqliteConnectionProvider Provider => _provider;

    public ListRepository Lists { get; }

    public DatabaseService Database { get; }

    public PersonRepository People { get; }

    public FeatureFlagRepository Features { get; }

    public CallRecordRepository Calls { get; }

    public PlaceRepository Places { get; }

    public LocationHistoryRepository History { get; }

    public PlaceTrackingSettingsStore TrackingSettings { get; }

    public ContactRepository Contacts { get; }

    public EmergencyAlertRepository EmergencyAlerts { get; }

    public EmergencySettingsStore EmergencySettings { get; }

    public CardRepository Cards { get; }

    public ScoringExclusionRepository ScoringExclusions { get; }

    public ProactiveDeliveryRepository ProactiveDeliveries { get; }

    public ScoreRepository Scores { get; }

    public QuizHighScoreRepository HighScores { get; }

    public GameSessionRepository GameSessions { get; }

    public QuizControlRepository QuizControls { get; }

    public ProfileAnswerRepository ProfileAnswers { get; }

    public DiceQuizRoundRepository DiceQuizRounds { get; }

    public AlarmRepository Alarms { get; }

    public DrawingRoundRepository DrawingRounds { get; }

    public async ValueTask DisposeAsync()
    {
        await _provider.DisposeAsync();
        File.Delete(_path);
    }
}
