using System.Globalization;
using Microsoft.Extensions.Logging;

namespace Erinnerfant.Services.Diagnostics;

/// <summary>
/// Keeps the last unhandled exception in a local file, so crashes on a user's device (for example
/// during startup, before any UI exists) stay diagnosable without a debugger attached.
/// </summary>
public sealed class CrashLog
{
    /// <summary>The file name used inside the app data directory.</summary>
    public const string DefaultFileName = "last-crash.txt";

    private readonly TimeProvider _timeProvider;
    private readonly object _writeLock = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="CrashLog"/> class.
    /// </summary>
    /// <param name="filePath">Full path of the crash file; it is overwritten by every new crash.</param>
    /// <param name="timeProvider">Source of the crash timestamp.</param>
    public CrashLog(string filePath, TimeProvider timeProvider)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ArgumentNullException.ThrowIfNull(timeProvider);
        FilePath = filePath;
        _timeProvider = timeProvider;
    }

    /// <summary>Gets the full path of the crash file.</summary>
    public string FilePath { get; }

    /// <summary>
    /// Gets or sets the logger crashes are also reported to; it is attached once the DI container exists,
    /// so crashes before that point only reach the file.
    /// </summary>
    public ILogger? Logger { get; set; }

    /// <summary>
    /// Records <paramref name="exception"/> in the crash file and the logger. Never throws, because it
    /// runs inside the global exception handlers.
    /// </summary>
    /// <param name="source">The handler that caught the exception.</param>
    /// <param name="exception">The unhandled exception.</param>
    public void Record(string source, Exception exception)
    {
        try
        {
            Logger?.LogCritical(exception, "Unhandled exception from {Source}", source);
        }
        catch
        {
            // A failing logger must not hide the crash file.
        }

        try
        {
            var timestamp = _timeProvider.GetLocalNow().ToString("O", CultureInfo.InvariantCulture);
            var content = $"{timestamp} [{source}]{Environment.NewLine}{exception}{Environment.NewLine}";
            lock (_writeLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                File.WriteAllText(FilePath, content);
            }
        }
        catch
        {
            // Nothing left to report to; the original exception continues to the runtime.
        }
    }

    /// <summary>Returns the content of the crash file, or <see langword="null"/> if no crash was recorded.</summary>
    public string? ReadLast()
    {
        try
        {
            return File.Exists(FilePath) ? File.ReadAllText(FilePath) : null;
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>Reports a crash recorded by an earlier run to <see cref="Logger"/>.</summary>
    public void ReportPreviousCrash()
    {
        if (Logger is not null && ReadLast() is { } previous)
        {
            Logger.LogWarning("The previous run crashed; details in {Path}:{NewLine}{Crash}", FilePath, Environment.NewLine, previous);
        }
    }
}
