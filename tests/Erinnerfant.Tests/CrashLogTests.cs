using Erinnerfant.Services.Diagnostics;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Tests;

public sealed class CrashLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), $"erinnerfant-crash-{Guid.NewGuid():N}");
    private readonly FixedTimeProvider _time = new(new DateTimeOffset(2026, 12, 11, 9, 0, 0, TimeSpan.Zero));

    private string FilePath => Path.Combine(_directory, CrashLog.DefaultFileName);

    [Fact]
    public void ReadLast_WithoutCrash_ReturnsNull()
    {
        Assert.Null(new CrashLog(FilePath, _time).ReadLast());
    }

    [Fact]
    public void Record_WritesSourceTimestampAndException()
    {
        var log = new CrashLog(FilePath, _time);

        log.Record("AppDomain.UnhandledException", new InvalidOperationException("StaticResource not found"));

        var content = log.ReadLast();
        Assert.NotNull(content);
        Assert.Contains("2026-12-11T09:00:00", content);
        Assert.Contains("[AppDomain.UnhandledException]", content);
        Assert.Contains("System.InvalidOperationException: StaticResource not found", content);
    }

    [Fact]
    public void Record_KeepsOnlyTheLastCrash()
    {
        var log = new CrashLog(FilePath, _time);

        log.Record("first", new InvalidOperationException("old"));
        log.Record("second", new InvalidOperationException("new"));

        var content = log.ReadLast()!;
        Assert.DoesNotContain("old", content);
        Assert.Contains("new", content);
    }

    [Fact]
    public void Record_ReportsToTheLogger()
    {
        var logger = new RecordingLogger();
        var log = new CrashLog(FilePath, _time) { Logger = logger };

        log.Record("TaskScheduler.UnobservedTaskException", new InvalidOperationException("boom"));

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Critical, entry.Level);
        Assert.IsType<InvalidOperationException>(entry.Exception);
    }

    [Fact]
    public void Record_WithUnwritablePathOrFailingLogger_DoesNotThrow()
    {
        var blocker = Path.Combine(_directory, "file");
        Directory.CreateDirectory(_directory);
        File.WriteAllText(blocker, string.Empty);
        var log = new CrashLog(Path.Combine(blocker, CrashLog.DefaultFileName), _time) { Logger = new ThrowingLogger() };

        var thrown = Record.Exception(() => log.Record("test", new InvalidOperationException()));

        Assert.Null(thrown);
    }

    [Fact]
    public void ReportPreviousCrash_LogsAWarningWithTheRecordedCrash()
    {
        new CrashLog(FilePath, _time).Record("earlier run", new InvalidOperationException("startup"));
        var logger = new RecordingLogger();

        new CrashLog(FilePath, _time) { Logger = logger }.ReportPreviousCrash();

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.Level);
        Assert.Contains("startup", entry.Message);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private sealed record LogEntry(LogLevel Level, string Message, Exception? Exception);

    private sealed class RecordingLogger : ILogger
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
    }

    private sealed class ThrowingLogger : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            throw new InvalidOperationException("logger failed");
    }
}
